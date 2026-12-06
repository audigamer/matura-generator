using System.Collections.Concurrent;
using System.Text.Json;
using MaturaGenerator.Data;
using MaturaGenerator.Hubs;
using MaturaGenerator.Models;
using MaturaGenerator.Models.ViewModels;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace MaturaGenerator.Services;

public class MatchService(
    IServiceScopeFactory scopeFactory,
    IHubContext<MatchHub> hubContext) : IMatchService
{
    private const int QueueBotTimeoutSeconds = 8;
    private const int GracePeriodSeconds = 20;
    private const decimal PrecisionTolerance = 0.01m;
    private const string BotUserId = "BOT";

    private readonly object _queueLock = new();
    private QueuedPlayer? _waitingPlayer;
    private readonly ConcurrentDictionary<Guid, ActiveMatchState> _activeMatches = new();

    public async Task JoinQueueAsync(string userId, string username, string connectionId)
    {
        QueuedPlayer? matchedOpponent = null;
        QueuedPlayer? newWaiting = null;

        lock (_queueLock)
        {
            if (_waitingPlayer != null)
            {
                if (_waitingPlayer.UserId == userId)
                {
                    _waitingPlayer.Cts.Cancel();
                    _waitingPlayer = new QueuedPlayer(userId, username, connectionId);
                    newWaiting = _waitingPlayer;
                }
                else
                {
                    matchedOpponent = _waitingPlayer;
                    _waitingPlayer = null;
                    matchedOpponent.Cts.Cancel();
                }
            }
            else
            {
                _waitingPlayer = new QueuedPlayer(userId, username, connectionId);
                newWaiting = _waitingPlayer;
            }
        }

        if (matchedOpponent != null)
        {
            var current = new QueuedPlayer(userId, username, connectionId);
            await CreateMatchAsync(matchedOpponent, current);
            return;
        }

        if (newWaiting != null)
        {
            _ = WaitForOpponentOrSpawnBotAsync(newWaiting);
        }
    }

    public void LeaveQueue(string userId, string? connectionId = null)
    {
        lock (_queueLock)
        {
            if (_waitingPlayer == null || _waitingPlayer.UserId != userId)
            {
                return;
            }

            if (connectionId != null && _waitingPlayer.ConnectionId != connectionId)
            {
                return;
            }

            _waitingPlayer.Cts.Cancel();
            _waitingPlayer = null;
        }
    }

    private async Task WaitForOpponentOrSpawnBotAsync(QueuedPlayer queued)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(QueueBotTimeoutSeconds), queued.Cts.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        bool shouldSpawnBot = false;
        lock (_queueLock)
        {
            if (_waitingPlayer == queued)
            {
                _waitingPlayer = null;
                shouldSpawnBot = true;
            }
        }

        if (shouldSpawnBot)
        {
            await CreateMatchAsync(queued, opponent: null);
        }
    }

    private async Task CreateMatchAsync(QueuedPlayer p1, QueuedPlayer? opponent)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<MaturaDbContext>();
            var testTemplateService = scope.ServiceProvider.GetRequiredService<ITestTemplateService>();
            var problemGenerator = scope.ServiceProvider.GetRequiredService<IProblemGeneratorService>();

            var validTestIds = await context.TestTemplates
                .AsNoTracking()
                .Where(t => t.Slots.Any())
                .Select(t => t.Id)
                .ToListAsync();

            if (validTestIds.Count == 0)
            {
                await NotifyQueueErrorAsync(p1, opponent, "Няма налични тестове за провеждане на дуел.");
                return;
            }

            var chosenTestId = validTestIds[Random.Shared.Next(validTestIds.Count)];
            var testTemplate = await testTemplateService.GetByIdWithDetailsAsync(chosenTestId);
            if (testTemplate == null)
            {
                await NotifyQueueErrorAsync(p1, opponent, "Неуспешно зареждане на тест за дуела.");
                return;
            }

            var generatedProblems = new List<(ProblemTemplate Template, GeneratedProblem Problem)>();
            foreach (var slot in testTemplate.Slots.OrderBy(s => s.OrderIndex))
            {
                var candidates = slot.ProblemGroup.Templates
                    .OrderBy(_ => Random.Shared.Next())
                    .ToList();

                foreach (var template in candidates)
                {
                    try
                    {
                        var generated = problemGenerator.Generate(template);
                        generatedProblems.Add((template, generated));
                        break;
                    }
                    catch (ProblemGenerationException)
                    {
                        // Try next template in group
                    }
                }
            }

            if (generatedProblems.Count == 0)
            {
                await NotifyQueueErrorAsync(p1, opponent, "Не успяхме да генерираме задачи за дуела.");
                return;
            }

            var matchId = Guid.NewGuid();
            var now = DateTimeOffset.UtcNow;
            var totalSeconds = Math.Max(60, testTemplate.TimeLimitMinutes * 60);
            var expiresAt = now.AddSeconds(totalSeconds);
            bool isBotMatch = opponent == null;

            var p1Session = BuildTestSession(p1.UserId, testTemplate.Id, matchId, now, expiresAt, generatedProblems);
            context.TestSessions.Add(p1Session);

            TestSession? p2Session = null;
            if (!isBotMatch)
            {
                p2Session = BuildTestSession(opponent!.UserId, testTemplate.Id, matchId, now, expiresAt, generatedProblems);
                context.TestSessions.Add(p2Session);
            }

            var match = new Match
            {
                Id = matchId,
                TestTemplateId = testTemplate.Id,
                Player1Id = p1.UserId,
                Player2Id = opponent?.UserId,
                IsBotMatch = isBotMatch,
                Player1SessionId = p1Session.Id,
                Player2SessionId = p2Session?.Id,
                StartedAtUtc = now
            };

            context.Matches.Add(match);
            await context.SaveChangesAsync();

            var state = new ActiveMatchState
            {
                MatchId = matchId,
                TestTemplateId = testTemplate.Id,
                Title = testTemplate.Title,
                TotalQuestions = generatedProblems.Count,
                TotalTimeSeconds = totalSeconds,
                StartedAtUtc = now,
                ExpiresAtUtc = expiresAt,
                IsBotMatch = isBotMatch,
                Player1 = new MatchPlayerState
                {
                    UserId = p1.UserId,
                    DisplayName = p1.Username,
                    SessionId = p1Session.Id,
                    IsBot = false
                },
                Player2 = new MatchPlayerState
                {
                    UserId = opponent?.UserId ?? BotUserId,
                    DisplayName = opponent?.Username ?? "Бот",
                    SessionId = p2Session?.Id,
                    IsBot = isBotMatch
                }
            };

            _activeMatches[matchId] = state;

            _ = RunGlobalTimerAsync(state);
            if (isBotMatch)
            {
                _ = RunBotAsync(state);
            }

            await hubContext.Clients.Client(p1.ConnectionId).SendAsync("MatchFound", matchId);
            if (opponent != null)
            {
                await hubContext.Clients.Client(opponent.ConnectionId).SendAsync("MatchFound", matchId);
            }
        }
        catch
        {
            await NotifyQueueErrorAsync(p1, opponent, "Възникна грешка при стартиране на дуела.");
        }
    }

    private async Task NotifyQueueErrorAsync(QueuedPlayer p1, QueuedPlayer? p2, string message)
    {
        await hubContext.Clients.Client(p1.ConnectionId).SendAsync("MatchError", message);
        if (p2 != null)
        {
            await hubContext.Clients.Client(p2.ConnectionId).SendAsync("MatchError", message);
        }
    }

    private static TestSession BuildTestSession(
        string userId,
        int testTemplateId,
        Guid matchId,
        DateTimeOffset now,
        DateTimeOffset expiresAt,
        List<(ProblemTemplate Template, GeneratedProblem Problem)> problems)
    {
        var session = new TestSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TestTemplateId = testTemplateId,
            MatchId = matchId,
            StartedAtUtc = now,
            ExpiresAtUtc = expiresAt,
            Status = TestSessionStatus.InProgress,
            TotalQuestions = problems.Count
        };

        for (int i = 0; i < problems.Count; i++)
        {
            var (template, problem) = problems[i];
            session.Questions.Add(new TestSessionQuestion
            {
                TestSessionId = session.Id,
                OrderIndex = i,
                ProblemTemplateId = template.Id,
                Title = template.Title,
                TargetGrade = template.TargetGrade,
                RenderedText = problem.RenderedText,
                AnswerInputJson = JsonSerializer.Serialize(problem.AnswerInput),
                ExpectedAnswer = problem.ExpectedAnswer
            });
        }

        return session;
    }

    public async Task<MatchArenaViewModel?> GetArenaAsync(Guid matchId, string userId)
    {
        if (!_activeMatches.TryGetValue(matchId, out var state))
        {
            return null;
        }

        var (me, opp) = state.GetPlayersFor(userId);
        if (me == null || opp == null || !me.SessionId.HasValue)
        {
            return null;
        }

        using var scope = scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<MaturaDbContext>();
        var session = await context.TestSessions
            .AsNoTracking()
            .Include(s => s.Questions)
            .FirstOrDefaultAsync(s => s.Id == me.SessionId.Value);

        if (session == null)
        {
            return null;
        }

        await state.Lock.WaitAsync();
        try
        {
            var now = DateTimeOffset.UtcNow;
            var remainingSeconds = Math.Max(0, (int)(state.ExpiresAtUtc - now).TotalSeconds);
            var graceRemaining = state.GraceEndsAtUtc.HasValue
                ? Math.Max(0, (int)(state.GraceEndsAtUtc.Value - now).TotalSeconds)
                : 0;

            return new MatchArenaViewModel
            {
                MatchId = state.MatchId,
                Title = state.Title,
                CurrentUserId = userId,
                OpponentName = opp.DisplayName,
                IsBotMatch = state.IsBotMatch,
                TotalTimeSeconds = state.TotalTimeSeconds,
                RemainingSeconds = remainingSeconds,
                MyScore = me.Score,
                MyAnsweredCount = me.AnsweredCount,
                OpponentScore = opp.Score,
                OpponentAnsweredCount = opp.AnsweredCount,
                TotalQuestions = state.TotalQuestions,
                IsMatchEnded = state.IsEnded,
                GracePeriodActive = state.GraceEndsAtUtc.HasValue && !state.IsEnded,
                GraceRemainingSeconds = graceRemaining,
                Problems = session.Questions
                    .OrderBy(q => q.OrderIndex)
                    .Select(q => new TestProblemViewModel
                    {
                        SessionId = session.Id,
                        Index = q.OrderIndex,
                        Title = q.Title,
                        TargetGrade = q.TargetGrade,
                        RenderedText = q.RenderedText,
                        AnswerInput = string.IsNullOrWhiteSpace(q.AnswerInputJson)
                            ? null
                            : JsonSerializer.Deserialize<GeneratedAnswerInput>(q.AnswerInputJson),
                        IsReadOnly = state.IsEnded || me.HasSubmitted || q.IsAnswered,
                        UserAnswer = q.UserAnswer,
                        ExpectedAnswer = q.ExpectedAnswer,
                        Status = q.Status
                    }).ToList()
            };
        }
        finally
        {
            state.Lock.Release();
        }
    }

    public async Task<bool> SaveDraftAsync(Guid matchId, string userId, int problemIndex, decimal answer)
    {
        if (!_activeMatches.TryGetValue(matchId, out var state))
        {
            return false;
        }

        await state.Lock.WaitAsync();
        try
        {
            var (me, _) = state.GetPlayersFor(userId);
            if (state.IsEnded || me == null || me.HasSubmitted || !me.SessionId.HasValue)
            {
                return false;
            }

            if (DateTimeOffset.UtcNow > state.ExpiresAtUtc)
            {
                return false;
            }

            using var scope = scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<MaturaDbContext>();
            var question = await context.TestSessionQuestions
                .FirstOrDefaultAsync(q => q.TestSessionId == me.SessionId.Value && q.OrderIndex == problemIndex);

            if (question == null || question.IsAnswered)
            {
                return false;
            }

            question.UserAnswer = answer;
            await context.SaveChangesAsync();
            return true;
        }
        finally
        {
            state.Lock.Release();
        }
    }

    public async Task<TestAnswerCheckResult> CheckProblemAsync(Guid matchId, string userId, int problemIndex, decimal answer)
    {
        if (!_activeMatches.TryGetValue(matchId, out var state))
        {
            return new TestAnswerCheckResult { Success = false, Message = "Мачът не беше намерен." };
        }

        await state.Lock.WaitAsync();
        try
        {
            var (me, opp) = state.GetPlayersFor(userId);
            if (me == null || opp == null || !me.SessionId.HasValue)
            {
                return new TestAnswerCheckResult { Success = false, Message = "Нямате достъп до този мач." };
            }

            var now = DateTimeOffset.UtcNow;
            var elapsedSeconds = Math.Max(0, (int)(now - state.StartedAtUtc).TotalSeconds);

            if (state.IsEnded || me.HasSubmitted || now > state.ExpiresAtUtc)
            {
                return new TestAnswerCheckResult
                {
                    Success = false,
                    TimeExpired = true,
                    Score = me.Score,
                    TotalProblems = state.TotalQuestions,
                    AnsweredCount = me.AnsweredCount,
                    ElapsedSeconds = elapsedSeconds,
                    Message = "Мачът вече приключи."
                };
            }

            using var scope = scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<MaturaDbContext>();
            var session = await context.TestSessions
                .Include(s => s.Questions)
                .FirstOrDefaultAsync(s => s.Id == me.SessionId.Value);

            if (session == null)
            {
                return new TestAnswerCheckResult { Success = false, Message = "Сесията не беше намерена." };
            }

            var question = session.Questions.FirstOrDefault(q => q.OrderIndex == problemIndex);
            if (question == null)
            {
                return new TestAnswerCheckResult { Success = false, Message = "Невалиден номер на задача." };
            }

            if (question.IsAnswered)
            {
                var alreadyCorrect = question.Status == QuestionStatus.Correct;
                return new TestAnswerCheckResult
                {
                    Success = true,
                    IsCorrect = alreadyCorrect,
                    CorrectAnswer = question.ExpectedAnswer,
                    Score = me.Score,
                    TotalProblems = state.TotalQuestions,
                    AnsweredCount = me.AnsweredCount,
                    IsCompleted = me.HasSubmitted,
                    ElapsedSeconds = elapsedSeconds,
                    Message = alreadyCorrect
                        ? "Тази задача вече е решена вярно."
                        : $"Тази задача вече е оценена. Верният отговор беше {question.ExpectedAnswer:0.####}."
                };
            }

            bool isCorrect = Math.Abs(question.ExpectedAnswer - answer) < PrecisionTolerance;
            question.UserAnswer = answer;
            question.Status = isCorrect ? QuestionStatus.Correct : QuestionStatus.Incorrect;
            question.AnsweredAtUtc = now;

            session.AnsweredCount++;
            me.AnsweredCount++;
            if (isCorrect)
            {
                session.Score++;
                me.Score++;
            }

            bool allAnswered = me.AnsweredCount >= state.TotalQuestions;
            if (allAnswered)
            {
                me.HasSubmitted = true;
                session.Status = TestSessionStatus.Completed;
                session.FinishedAtUtc = now;
            }

            await context.SaveChangesAsync();

            if (!opp.IsBot)
            {
                await hubContext.Clients.User(opp.UserId).SendAsync("OpponentProgress", new
                {
                    score = me.Score,
                    answeredCount = me.AnsweredCount
                });
            }

            // If opponent already submitted 100% and this player just made a mistake -> instant win for opponent!
            if (opp.HasSubmitted && opp.Score == state.TotalQuestions && me.HasMistake)
            {
                await EndMatchLockedAsync(state, opp.UserId, isDraw: false, MatchEndReason.InstantWinOpponentMistake);
            }
            else if (allAnswered)
            {
                await EvaluateAfterPlayerSubmitLockedAsync(state, me, opp);
            }

            return new TestAnswerCheckResult
            {
                Success = true,
                IsCorrect = isCorrect,
                CorrectAnswer = question.ExpectedAnswer,
                Score = me.Score,
                TotalProblems = state.TotalQuestions,
                AnsweredCount = me.AnsweredCount,
                IsCompleted = me.HasSubmitted,
                ElapsedSeconds = elapsedSeconds,
                Message = isCorrect
                    ? "Верен отговор! (+1 точка)"
                    : $"Грешен отговор. Верният отговор е {question.ExpectedAnswer:0.####}."
            };
        }
        finally
        {
            state.Lock.Release();
        }
    }

    public async Task<TestFinishResult> FinishPlayerAsync(
        Guid matchId,
        string userId,
        bool timeExpired,
        IReadOnlyDictionary<int, decimal>? pendingDrafts = null)
    {
        if (!_activeMatches.TryGetValue(matchId, out var state))
        {
            return new TestFinishResult { Success = false, Message = "Мачът не беше намерен." };
        }

        await state.Lock.WaitAsync();
        try
        {
            var (me, opp) = state.GetPlayersFor(userId);
            if (me == null || opp == null || !me.SessionId.HasValue)
            {
                return new TestFinishResult { Success = false, Message = "Нямате достъп до този мач." };
            }

            var now = DateTimeOffset.UtcNow;
            var elapsedSeconds = Math.Clamp((int)(now - state.StartedAtUtc).TotalSeconds, 0, state.TotalTimeSeconds);

            var problemsSummary = await FinalizeHumanSessionInDbAsync(
                me,
                state.TotalQuestions,
                timeExpired || now > state.ExpiresAtUtc,
                now,
                pendingDrafts);

            if (!state.IsEnded)
            {
                if (!opp.IsBot)
                {
                    await hubContext.Clients.User(opp.UserId).SendAsync("OpponentProgress", new
                    {
                        score = me.Score,
                        answeredCount = me.AnsweredCount
                    });
                }

                await EvaluateAfterPlayerSubmitLockedAsync(state, me, opp);
            }

            return new TestFinishResult
            {
                Success = true,
                Score = me.Score,
                TotalProblems = state.TotalQuestions,
                AnsweredCount = me.AnsweredCount,
                ElapsedSeconds = elapsedSeconds,
                TimeExpired = timeExpired,
                Message = "Тестът е предаден.",
                Problems = problemsSummary
            };
        }
        finally
        {
            state.Lock.Release();
        }
    }

    private async Task<List<TestProblemSummaryDto>> FinalizeHumanSessionInDbAsync(
        MatchPlayerState player,
        int totalQuestions,
        bool isExpired,
        DateTimeOffset now,
        IReadOnlyDictionary<int, decimal>? pendingDrafts = null)
    {
        using var scope = scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<MaturaDbContext>();
        var session = await context.TestSessions
            .Include(s => s.Questions)
            .FirstOrDefaultAsync(s => s.Id == player.SessionId!.Value);

        if (session == null)
        {
            return new List<TestProblemSummaryDto>();
        }

        if (!player.HasSubmitted)
        {
            if (pendingDrafts != null)
            {
                foreach (var (idx, draftVal) in pendingDrafts)
                {
                    var q = session.Questions.FirstOrDefault(x => x.OrderIndex == idx);
                    if (q != null && !q.IsAnswered)
                    {
                        q.UserAnswer = draftVal;
                    }
                }
            }

            foreach (var question in session.Questions.OrderBy(q => q.OrderIndex))
            {
                if (question.Status == QuestionStatus.Unchecked)
                {
                    if (question.UserAnswer.HasValue)
                    {
                        bool isCorrect = Math.Abs(question.ExpectedAnswer - question.UserAnswer.Value) < PrecisionTolerance;
                        question.Status = isCorrect ? QuestionStatus.Correct : QuestionStatus.Incorrect;
                        question.AnsweredAtUtc = now;
                        session.AnsweredCount++;
                        player.AnsweredCount++;
                        if (isCorrect)
                        {
                            session.Score++;
                            player.Score++;
                        }
                    }
                    else
                    {
                        question.Status = QuestionStatus.Incorrect;
                    }
                }
            }

            player.HasSubmitted = true;
            session.Status = isExpired ? TestSessionStatus.Expired : TestSessionStatus.Completed;
            session.FinishedAtUtc = now;
            await context.SaveChangesAsync();
        }

        return session.Questions
            .OrderBy(q => q.OrderIndex)
            .Select(q => new TestProblemSummaryDto
            {
                Index = q.OrderIndex,
                IsAnswered = q.IsAnswered && q.UserAnswer.HasValue,
                IsCorrect = q.Status == QuestionStatus.Correct,
                CorrectAnswer = q.ExpectedAnswer,
                UserAnswer = q.UserAnswer
            }).ToList();
    }

    private async Task EvaluateAfterPlayerSubmitLockedAsync(ActiveMatchState state, MatchPlayerState submitter, MatchPlayerState opponent)
    {
        if (state.IsEnded)
        {
            return;
        }

        if (opponent.HasSubmitted)
        {
            var (winnerId, isDraw) = DecideWinner(state.Player1, state.Player2);
            await EndMatchLockedAsync(state, winnerId, isDraw, MatchEndReason.BothSubmitted);
            return;
        }

        // Submitter finished with 100% correct!
        if (submitter.Score == state.TotalQuestions)
        {
            if (opponent.HasMistake)
            {
                await EndMatchLockedAsync(state, submitter.UserId, isDraw: false, MatchEndReason.InstantWinOpponentMistake);
                return;
            }

            if (state.GraceCts == null)
            {
                var remainingGlobal = (int)Math.Max(1, (state.ExpiresAtUtc - DateTimeOffset.UtcNow).TotalSeconds);
                var graceSeconds = Math.Min(GracePeriodSeconds, remainingGlobal);
                state.GraceCts = new CancellationTokenSource();
                state.GraceEndsAtUtc = DateTimeOffset.UtcNow.AddSeconds(graceSeconds);

                await hubContext.Clients.Group(MatchHub.GetGroupName(state.MatchId)).SendAsync("GracePeriodStarted", new
                {
                    finisherId = submitter.UserId,
                    finisherName = submitter.DisplayName,
                    seconds = graceSeconds
                });

                _ = RunGraceTimerAsync(state, graceSeconds, state.GraceCts.Token);
            }
        }
    }

    private static (string? WinnerId, bool IsDraw) DecideWinner(MatchPlayerState p1, MatchPlayerState p2)
    {
        if (p1.Score == p2.Score)
        {
            return (null, true);
        }

        return p1.Score > p2.Score ? (p1.UserId, false) : (p2.UserId, false);
    }

    private async Task RunGlobalTimerAsync(ActiveMatchState state)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(state.TotalTimeSeconds), state.GlobalCts.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        await state.Lock.WaitAsync();
        try
        {
            if (state.IsEnded) return;

            var now = DateTimeOffset.UtcNow;
            if (!state.Player1.HasSubmitted && !state.Player1.IsBot)
            {
                await FinalizeHumanSessionInDbAsync(state.Player1, state.TotalQuestions, true, now);
            }
            if (!state.Player2.HasSubmitted && !state.Player2.IsBot)
            {
                await FinalizeHumanSessionInDbAsync(state.Player2, state.TotalQuestions, true, now);
            }
            state.Player2.HasSubmitted = true;

            var (winnerId, isDraw) = DecideWinner(state.Player1, state.Player2);
            await EndMatchLockedAsync(state, winnerId, isDraw, MatchEndReason.GlobalTimerExpired);
        }
        finally
        {
            state.Lock.Release();
        }
    }

    private async Task RunGraceTimerAsync(ActiveMatchState state, int seconds, CancellationToken token)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(seconds), token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        await state.Lock.WaitAsync();
        try
        {
            if (state.IsEnded) return;

            var now = DateTimeOffset.UtcNow;
            if (!state.Player1.HasSubmitted && !state.Player1.IsBot)
            {
                await FinalizeHumanSessionInDbAsync(state.Player1, state.TotalQuestions, false, now);
            }
            if (!state.Player2.HasSubmitted && !state.Player2.IsBot)
            {
                await FinalizeHumanSessionInDbAsync(state.Player2, state.TotalQuestions, false, now);
            }
            state.Player2.HasSubmitted = true;

            var (winnerId, isDraw) = DecideWinner(state.Player1, state.Player2);
            await EndMatchLockedAsync(state, winnerId, isDraw, MatchEndReason.GracePeriodExpired);
        }
        finally
        {
            state.Lock.Release();
        }
    }

    private async Task RunBotAsync(ActiveMatchState state)
    {
        // Bot accuracy: 50% to 100% in steps of 5%
        int accuracyPercent = 50 + Random.Shared.Next(11) * 5;
        int total = state.TotalQuestions;
        int targetCorrect = (int)Math.Round(total * (accuracyPercent / 100.0));

        var plan = Enumerable.Repeat(true, targetCorrect)
            .Concat(Enumerable.Repeat(false, Math.Max(0, total - targetCorrect)))
            .OrderBy(_ => Random.Shared.Next())
            .ToList();

        var token = state.GlobalCts.Token;

        for (int i = 0; i < total; i++)
        {
            // Randomized sliding window per problem: min in [10, 30]s, max in [40, 70]s
            int minDelay = Random.Shared.Next(10, 31);
            int maxDelay = Random.Shared.Next(40, 71);
            int delaySeconds = Random.Shared.Next(minDelay, maxDelay + 1);

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(delaySeconds), token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            await state.Lock.WaitAsync();
            try
            {
                if (state.IsEnded || state.Player2.HasSubmitted)
                {
                    return;
                }

                state.Player2.AnsweredCount++;
                if (plan[i])
                {
                    state.Player2.Score++;
                }

                await hubContext.Clients.User(state.Player1.UserId).SendAsync("OpponentProgress", new
                {
                    score = state.Player2.Score,
                    answeredCount = state.Player2.AnsweredCount
                });

                if (state.Player1.HasSubmitted && state.Player1.Score == state.TotalQuestions && state.Player2.HasMistake)
                {
                    await EndMatchLockedAsync(state, state.Player1.UserId, isDraw: false, MatchEndReason.InstantWinOpponentMistake);
                    return;
                }
            }
            finally
            {
                state.Lock.Release();
            }
        }

        await state.Lock.WaitAsync();
        try
        {
            if (state.IsEnded || state.Player2.HasSubmitted)
            {
                return;
            }

            state.Player2.HasSubmitted = true;
            await EvaluateAfterPlayerSubmitLockedAsync(state, state.Player2, state.Player1);
        }
        finally
        {
            state.Lock.Release();
        }
    }

    private async Task EndMatchLockedAsync(ActiveMatchState state, string? winnerId, bool isDraw, MatchEndReason reason)
    {
        if (state.IsEnded)
        {
            return;
        }

        state.IsEnded = true;
        state.GlobalCts.Cancel();
        state.GraceCts?.Cancel();

        using var scope = scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<MaturaDbContext>();
        var match = await context.Matches.FirstOrDefaultAsync(m => m.Id == state.MatchId);
        if (match != null)
        {
            match.WinnerId = winnerId;
            match.IsDraw = isDraw;
            match.EndReason = reason;
            match.EndedAtUtc = DateTimeOffset.UtcNow;
            await context.SaveChangesAsync();
        }

        var payload = new MatchEndedPayload
        {
            MatchId = state.MatchId,
            WinnerId = winnerId,
            IsDraw = isDraw,
            EndReason = reason,
            TotalQuestions = state.TotalQuestions,
            Player1Id = state.Player1.UserId,
            Player1Name = state.Player1.DisplayName,
            Player1Score = state.Player1.Score,
            Player2Id = state.Player2.UserId,
            Player2Name = state.Player2.DisplayName,
            Player2Score = state.Player2.Score
        };

        await hubContext.Clients.Group(MatchHub.GetGroupName(state.MatchId)).SendAsync("MatchEnded", payload);
    }

    private sealed class QueuedPlayer(string userId, string username, string connectionId)
    {
        public string UserId { get; } = userId;
        public string Username { get; } = username;
        public string ConnectionId { get; } = connectionId;
        public CancellationTokenSource Cts { get; } = new();
    }

    private sealed class MatchPlayerState
    {
        public string UserId { get; init; } = string.Empty;
        public string DisplayName { get; init; } = string.Empty;
        public Guid? SessionId { get; init; }
        public bool IsBot { get; init; }
        public int Score { get; set; }
        public int AnsweredCount { get; set; }
        public bool HasSubmitted { get; set; }
        public bool HasMistake => AnsweredCount > Score;
    }

    private sealed class ActiveMatchState
    {
        public SemaphoreSlim Lock { get; } = new(1, 1);
        public Guid MatchId { get; init; }
        public int TestTemplateId { get; init; }
        public string Title { get; init; } = string.Empty;
        public int TotalQuestions { get; init; }
        public int TotalTimeSeconds { get; init; }
        public DateTimeOffset StartedAtUtc { get; init; }
        public DateTimeOffset ExpiresAtUtc { get; init; }
        public bool IsBotMatch { get; init; }
        public MatchPlayerState Player1 { get; init; } = null!;
        public MatchPlayerState Player2 { get; init; } = null!;
        public CancellationTokenSource GlobalCts { get; } = new();
        public CancellationTokenSource? GraceCts { get; set; }
        public DateTimeOffset? GraceEndsAtUtc { get; set; }
        public bool IsEnded { get; set; }

        public (MatchPlayerState? Me, MatchPlayerState? Opponent) GetPlayersFor(string userId)
        {
            if (Player1.UserId == userId) return (Player1, Player2);
            if (!Player2.IsBot && Player2.UserId == userId) return (Player2, Player1);
            return (null, null);
        }
    }
}
