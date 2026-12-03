using MaturaGenerator.Models;
using MaturaGenerator.Models.ViewModels;
using Microsoft.Extensions.Caching.Memory;

namespace MaturaGenerator.Services;

public class TestService(
    ITestTemplateService testTemplateService,
    IProblemGeneratorService problemGenerator,
    IMemoryCache cache) : ITestService
{
    private const decimal PrecisionTolerance = 0.01m;

    private static string GetCacheKey(Guid sessionId) => $"test_session_{sessionId}";

    public async Task<TestViewModel?> StartTestAsync(int testTemplateId, string userId)
    {
        var testTemplate = await testTemplateService.GetByIdWithDetailsAsync(testTemplateId);
        if (testTemplate == null)
        {
            return null;
        }

        var generatedProblems = new List<TestProblemState>();

        foreach (var slot in testTemplate.Slots.OrderBy(s => s.OrderIndex))
        {
            var candidates = slot.ProblemGroup.Templates
                .OrderBy(_ => Random.Shared.Next())
                .ToList();

            foreach (var template in candidates)
            {
                try
                {
                    var problem = problemGenerator.Generate(template);
                    generatedProblems.Add(new TestProblemState
                    {
                        Index = generatedProblems.Count,
                        TemplateId = template.Id,
                        Title = template.Title,
                        TargetGrade = template.TargetGrade,
                        RenderedText = problem.RenderedText,
                        ExpectedAnswer = problem.ExpectedAnswer,
                        AnswerInput = problem.AnswerInput
                    });
                    break;
                }
                catch (ProblemGenerationException)
                {
                    // Try the next template in the group if this one fails
                }
            }
        }

        var sessionId = Guid.NewGuid();
        var totalSeconds = Math.Max(60, testTemplate.TimeLimitMinutes * 60);
        var timeLimit = TimeSpan.FromSeconds(totalSeconds);

        var state = new TestSessionState
        {
            SessionId = sessionId,
            UserId = userId,
            StartedAt = DateTimeOffset.UtcNow,
            TimeLimit = timeLimit,
            Problems = generatedProblems
        };

        cache.Set(GetCacheKey(sessionId), state, timeLimit + TimeSpan.FromMinutes(5));

        return new TestViewModel
        {
            TestTemplateId = testTemplate.Id,
            Title = testTemplate.Title,
            SessionId = sessionId,
            TotalTimeSeconds = totalSeconds,
            Score = 0,
            Problems = generatedProblems.Select(p => new TestProblemViewModel
            {
                Index = p.Index,
                Title = p.Title,
                TargetGrade = p.TargetGrade,
                RenderedText = p.RenderedText,
                AnswerInput = p.AnswerInput
            }).ToList()
        };
    }

    public bool SaveDraft(Guid sessionId, string userId, int problemIndex, decimal answer)
    {
        if (!cache.TryGetValue(GetCacheKey(sessionId), out TestSessionState? state) || state == null)
        {
            return false;
        }

        lock (state.SyncLock)
        {
            if (state.IsFinished || !string.Equals(state.UserId, userId, StringComparison.Ordinal))
            {
                return false;
            }

            if (DateTimeOffset.UtcNow - state.StartedAt > state.TimeLimit)
            {
                return false;
            }

            if (problemIndex < 0 || problemIndex >= state.Problems.Count)
            {
                return false;
            }

            var problem = state.Problems[problemIndex];
            if (problem.IsAnswered)
            {
                return false;
            }

            problem.UserAnswer = answer;
            return true;
        }
    }

    public TestAnswerCheckResult CheckProblem(Guid sessionId, string userId, int problemIndex, decimal userAnswer)
    {
        if (!cache.TryGetValue(GetCacheKey(sessionId), out TestSessionState? state) || state == null)
        {
            return new TestAnswerCheckResult
            {
                Success = false,
                Message = "Тестовата сесия не беше намерена или е изтекла."
            };
        }

        lock (state.SyncLock)
        {
            if (!string.Equals(state.UserId, userId, StringComparison.Ordinal))
            {
                return new TestAnswerCheckResult
                {
                    Success = false,
                    Message = "Нямате достъп до тази тестова сесия."
                };
            }

            var elapsed = DateTimeOffset.UtcNow - state.StartedAt;
            var elapsedSeconds = (int)elapsed.TotalSeconds;

            if (state.IsFinished || elapsed > state.TimeLimit)
            {
                return new TestAnswerCheckResult
                {
                    Success = false,
                    TimeExpired = true,
                    Score = state.Score,
                    TotalProblems = state.Problems.Count,
                    AnsweredCount = state.AnsweredCount,
                    ElapsedSeconds = elapsedSeconds,
                    Message = "Времето за теста изтече!"
                };
            }

            if (problemIndex < 0 || problemIndex >= state.Problems.Count)
            {
                return new TestAnswerCheckResult
                {
                    Success = false,
                    Message = "Невалиден номер на задача."
                };
            }

            var problem = state.Problems[problemIndex];
            if (problem.IsAnswered)
            {
                var alreadyCorrect = problem.IsCorrect!.Value;
                return new TestAnswerCheckResult
                {
                    Success = true,
                    IsCorrect = alreadyCorrect,
                    CorrectAnswer = problem.ExpectedAnswer,
                    Score = state.Score,
                    TotalProblems = state.Problems.Count,
                    AnsweredCount = state.AnsweredCount,
                    IsCompleted = state.AnsweredCount >= state.Problems.Count,
                    ElapsedSeconds = elapsedSeconds,
                    Message = alreadyCorrect
                        ? "Тази задача вече е решена вярно."
                        : $"Тази задача вече е оценена. Верният отговор беше {problem.ExpectedAnswer}."
                };
            }

            bool isCorrect = Math.Abs(problem.ExpectedAnswer - userAnswer) < PrecisionTolerance;
            problem.UserAnswer = userAnswer;
            problem.IsCorrect = isCorrect;

            state.AnsweredCount++;
            if (isCorrect)
            {
                state.Score++;
            }

            bool isCompleted = state.AnsweredCount >= state.Problems.Count;
            if (isCompleted)
            {
                state.IsFinished = true;
            }

            return new TestAnswerCheckResult
            {
                Success = true,
                IsCorrect = isCorrect,
                CorrectAnswer = problem.ExpectedAnswer,
                Score = state.Score,
                TotalProblems = state.Problems.Count,
                AnsweredCount = state.AnsweredCount,
                IsCompleted = isCompleted,
                ElapsedSeconds = elapsedSeconds,
                Message = isCorrect
                    ? "Верен отговор! (+1 точка)"
                    : $"Грешен отговор. Верният отговор е {problem.ExpectedAnswer}."
            };
        }
    }

    public TestFinishResult FinishTest(
        Guid sessionId,
        string userId,
        bool timeExpired,
        IReadOnlyDictionary<int, decimal>? pendingDrafts = null)
    {
        if (!cache.TryGetValue(GetCacheKey(sessionId), out TestSessionState? state) || state == null)
        {
            return new TestFinishResult
            {
                Success = false,
                Message = "Тестовата сесия не беше намерена или е изтекла."
            };
        }

        lock (state.SyncLock)
        {
            if (!string.Equals(state.UserId, userId, StringComparison.Ordinal))
            {
                return new TestFinishResult
                {
                    Success = false,
                    Message = "Нямате достъп до тази тестова сесия."
                };
            }

            var elapsed = DateTimeOffset.UtcNow - state.StartedAt;
            var elapsedSeconds = Math.Min((int)state.TimeLimit.TotalSeconds, (int)elapsed.TotalSeconds);
            bool isExpired = timeExpired || elapsed > state.TimeLimit;

            if (!state.IsFinished)
            {
                if (pendingDrafts != null)
                {
                    foreach (var (idx, draftVal) in pendingDrafts)
                    {
                        if (idx >= 0 && idx < state.Problems.Count && !state.Problems[idx].IsAnswered)
                        {
                            state.Problems[idx].UserAnswer = draftVal;
                        }
                    }
                }

                foreach (var problem in state.Problems)
                {
                    if (!problem.IsAnswered && problem.UserAnswer.HasValue)
                    {
                        bool isCorrect = Math.Abs(problem.ExpectedAnswer - problem.UserAnswer.Value) < PrecisionTolerance;
                        problem.IsCorrect = isCorrect;
                        state.AnsweredCount++;
                        if (isCorrect)
                        {
                            state.Score++;
                        }
                    }
                }

                state.IsFinished = true;
            }

            return new TestFinishResult
            {
                Success = true,
                Score = state.Score,
                TotalProblems = state.Problems.Count,
                AnsweredCount = state.AnsweredCount,
                ElapsedSeconds = elapsedSeconds,
                TimeExpired = isExpired,
                Message = isExpired ? "Времето изтече!" : "Тестът е завършен!",
                Problems = state.Problems.Select(p => new TestProblemSummaryDto
                {
                    Index = p.Index,
                    IsAnswered = p.IsAnswered,
                    IsCorrect = p.IsCorrect == true,
                    CorrectAnswer = p.ExpectedAnswer,
                    UserAnswer = p.UserAnswer
                }).ToList()
            };
        }
    }
}
