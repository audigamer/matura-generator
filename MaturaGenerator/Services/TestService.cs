using System.Text.Json;
using MaturaGenerator.Data;
using MaturaGenerator.Models;
using MaturaGenerator.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace MaturaGenerator.Services;

public class TestService(
    MaturaDbContext context,
    ITestTemplateService testTemplateService,
    IProblemGeneratorService problemGenerator) : ITestService
{
    private const decimal PrecisionTolerance = 0.01m;

    public async Task<TestViewModel?> StartTestAsync(int testTemplateId, string userId)
    {
        var testTemplate = await testTemplateService.GetByIdWithDetailsAsync(testTemplateId);
        if (testTemplate == null)
        {
            return null;
        }

        var now = DateTimeOffset.UtcNow;
        var totalSeconds = Math.Max(60, testTemplate.TimeLimitMinutes * 60);
        var session = new TestSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TestTemplateId = testTemplate.Id,
            StartedAtUtc = now,
            ExpiresAtUtc = now.AddSeconds(totalSeconds),
            Status = TestSessionStatus.InProgress
        };

        var viewProblems = new List<TestProblemViewModel>();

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
                    var index = session.Questions.Count;

                    session.Questions.Add(new TestSessionQuestion
                    {
                        TestSessionId = session.Id,
                        OrderIndex = index,
                        ProblemTemplateId = template.Id,
                        Title = template.Title,
                        TargetGrade = template.TargetGrade,
                        RenderedText = problem.RenderedText,
                        AnswerInputJson = JsonSerializer.Serialize(problem.AnswerInput),
                        ExpectedAnswer = problem.ExpectedAnswer
                    });

                    viewProblems.Add(new TestProblemViewModel
                    {
                        SessionId = session.Id,
                        Index = index,
                        Title = template.Title,
                        TargetGrade = template.TargetGrade,
                        RenderedText = problem.RenderedText,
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

        session.TotalQuestions = session.Questions.Count;

        context.TestSessions.Add(session);
        await context.SaveChangesAsync();

        return new TestViewModel
        {
            TestTemplateId = testTemplate.Id,
            Title = testTemplate.Title,
            SessionId = session.Id,
            TotalTimeSeconds = totalSeconds,
            Score = 0,
            Problems = viewProblems
        };
    }

    public async Task<bool> SaveDraftAsync(Guid sessionId, string userId, int problemIndex, decimal answer)
    {
        var session = await context.TestSessions
            .Include(s => s.Questions)
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session == null
            || session.Status != TestSessionStatus.InProgress
            || !string.Equals(session.UserId, userId, StringComparison.Ordinal)
            || DateTimeOffset.UtcNow > session.ExpiresAtUtc)
        {
            return false;
        }

        var question = session.Questions.FirstOrDefault(q => q.OrderIndex == problemIndex);
        if (question == null || question.IsAnswered)
        {
            return false;
        }

        question.UserAnswer = answer;
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<TestAnswerCheckResult> CheckProblemAsync(Guid sessionId, string userId, int problemIndex, decimal userAnswer)
    {
        var session = await context.TestSessions
            .Include(s => s.Questions)
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session == null)
        {
            return new TestAnswerCheckResult
            {
                Success = false,
                Message = "Тестовата сесия не беше намерена."
            };
        }

        if (!string.Equals(session.UserId, userId, StringComparison.Ordinal))
        {
            return new TestAnswerCheckResult
            {
                Success = false,
                Message = "Нямате достъп до тази тестова сесия."
            };
        }

        var now = DateTimeOffset.UtcNow;
        var elapsedSeconds = Math.Max(0, (int)(now - session.StartedAtUtc).TotalSeconds);

        if (session.Status != TestSessionStatus.InProgress || now > session.ExpiresAtUtc)
        {
            return new TestAnswerCheckResult
            {
                Success = false,
                TimeExpired = true,
                Score = session.Score,
                TotalProblems = session.TotalQuestions,
                AnsweredCount = session.AnsweredCount,
                ElapsedSeconds = elapsedSeconds,
                Message = "Времето за теста изтече!"
            };
        }

        var question = session.Questions.FirstOrDefault(q => q.OrderIndex == problemIndex);
        if (question == null)
        {
            return new TestAnswerCheckResult
            {
                Success = false,
                Message = "Невалиден номер на задача."
            };
        }

        if (question.IsAnswered)
        {
            var alreadyCorrect = question.Status == QuestionStatus.Correct;
            return new TestAnswerCheckResult
            {
                Success = true,
                IsCorrect = alreadyCorrect,
                CorrectAnswer = question.ExpectedAnswer,
                Score = session.Score,
                TotalProblems = session.TotalQuestions,
                AnsweredCount = session.AnsweredCount,
                IsCompleted = session.AnsweredCount >= session.TotalQuestions,
                ElapsedSeconds = elapsedSeconds,
                Message = alreadyCorrect
                    ? "Тази задача вече е решена вярно."
                    : $"Тази задача вече е оценена. Верният отговор беше {question.ExpectedAnswer:0.####}."
            };
        }

        bool isCorrect = Math.Abs(question.ExpectedAnswer - userAnswer) < PrecisionTolerance;
        question.UserAnswer = userAnswer;
        question.Status = isCorrect ? QuestionStatus.Correct : QuestionStatus.Incorrect;
        question.AnsweredAtUtc = now;

        session.AnsweredCount++;
        if (isCorrect)
        {
            session.Score++;
        }

        bool isCompleted = session.AnsweredCount >= session.TotalQuestions;
        if (isCompleted)
        {
            session.Status = TestSessionStatus.Completed;
            session.FinishedAtUtc = now;
        }

        await context.SaveChangesAsync();

        return new TestAnswerCheckResult
        {
            Success = true,
            IsCorrect = isCorrect,
            CorrectAnswer = question.ExpectedAnswer,
            Score = session.Score,
            TotalProblems = session.TotalQuestions,
            AnsweredCount = session.AnsweredCount,
            IsCompleted = isCompleted,
            ElapsedSeconds = elapsedSeconds,
            Message = isCorrect
                ? "Верен отговор! (+1 точка)"
                : $"Грешен отговор. Верният отговор е {question.ExpectedAnswer:0.####}."
        };
    }

    public async Task<TestFinishResult> FinishTestAsync(
        Guid sessionId,
        string userId,
        bool timeExpired,
        IReadOnlyDictionary<int, decimal>? pendingDrafts = null)
    {
        var session = await context.TestSessions
            .Include(s => s.Questions)
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session == null)
        {
            return new TestFinishResult
            {
                Success = false,
                Message = "Тестовата сесия не беше намерена."
            };
        }

        if (!string.Equals(session.UserId, userId, StringComparison.Ordinal))
        {
            return new TestFinishResult
            {
                Success = false,
                Message = "Нямате достъп до тази тестова сесия."
            };
        }

        var now = DateTimeOffset.UtcNow;
        var totalLimitSeconds = Math.Max(1, (int)(session.ExpiresAtUtc - session.StartedAtUtc).TotalSeconds);
        var elapsedSeconds = Math.Clamp((int)(now - session.StartedAtUtc).TotalSeconds, 0, totalLimitSeconds);
        bool isExpired = timeExpired || now > session.ExpiresAtUtc || session.Status == TestSessionStatus.Expired;

        if (session.Status == TestSessionStatus.InProgress)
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
                        if (isCorrect)
                        {
                            session.Score++;
                        }
                    }
                    else
                    {
                        question.Status = QuestionStatus.Incorrect;
                    }
                }
            }

            session.Status = isExpired ? TestSessionStatus.Expired : TestSessionStatus.Completed;
            session.FinishedAtUtc = now;

            await context.SaveChangesAsync();
        }

        return new TestFinishResult
        {
            Success = true,
            Score = session.Score,
            TotalProblems = session.TotalQuestions,
            AnsweredCount = session.AnsweredCount,
            ElapsedSeconds = elapsedSeconds,
            TimeExpired = session.Status == TestSessionStatus.Expired,
            Message = session.Status == TestSessionStatus.Expired ? "Времето изтече!" : "Тестът е завършен!",
            Problems = session.Questions
                .OrderBy(q => q.OrderIndex)
                .Select(q => new TestProblemSummaryDto
                {
                    Index = q.OrderIndex,
                    IsAnswered = q.IsAnswered && q.UserAnswer.HasValue,
                    IsCorrect = q.Status == QuestionStatus.Correct,
                    CorrectAnswer = q.ExpectedAnswer,
                    UserAnswer = q.UserAnswer
                }).ToList()
        };
    }

    public async Task<List<TestHistoryItemViewModel>> GetUserHistoryAsync(string userId)
    {
        return await context.TestSessions
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            .Include(s => s.TestTemplate)
            .OrderByDescending(s => s.StartedAtUtc)
            .Select(s => new TestHistoryItemViewModel
            {
                SessionId = s.Id,
                TestTemplateId = s.TestTemplateId,
                Title = s.TestTemplate.Title,
                TargetGrade = s.TestTemplate.TargetGrade,
                Score = s.Score,
                TotalQuestions = s.TotalQuestions,
                AnsweredCount = s.AnsweredCount,
                Status = s.Status,
                StartedAtUtc = s.StartedAtUtc,
                FinishedAtUtc = s.FinishedAtUtc
            })
            .ToListAsync();
    }

    public async Task<PagedResult<TestHistoryItemViewModel>> GetPagedUserHistoryAsync(string userId, ListFilterQuery filter)
    {
        var query = context.TestSessions
            .AsNoTracking()
            .Where(s => s.UserId == userId);

        var search = filter.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(s => s.TestTemplate.Title.Contains(search));
        }

        if (filter.MinGrade.HasValue)
        {
            query = query.Where(s => s.TestTemplate.TargetGrade >= filter.MinGrade.Value);
        }

        if (filter.MaxGrade.HasValue)
        {
            query = query.Where(s => s.TestTemplate.TargetGrade <= filter.MaxGrade.Value);
        }

        return await query
            .OrderByDescending(s => s.StartedAtUtc)
            .Select(s => new TestHistoryItemViewModel
            {
                SessionId = s.Id,
                TestTemplateId = s.TestTemplateId,
                Title = s.TestTemplate.Title,
                TargetGrade = s.TestTemplate.TargetGrade,
                Score = s.Score,
                TotalQuestions = s.TotalQuestions,
                AnsweredCount = s.AnsweredCount,
                Status = s.Status,
                StartedAtUtc = s.StartedAtUtc,
                FinishedAtUtc = s.FinishedAtUtc
            })
            .ToPagedResultAsync(filter);
    }

    public async Task<TestDetailsViewModel?> GetSessionDetailsAsync(Guid sessionId, string userId)
    {
        var session = await context.TestSessions
            .AsNoTracking()
            .Include(s => s.TestTemplate)
            .Include(s => s.Questions)
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId);

        if (session == null)
        {
            return null;
        }

        return new TestDetailsViewModel
        {
            SessionId = session.Id,
            TestTemplateId = session.TestTemplateId,
            Title = session.TestTemplate.Title,
            Score = session.Score,
            TotalQuestions = session.TotalQuestions,
            Status = session.Status,
            StartedAtUtc = session.StartedAtUtc,
            FinishedAtUtc = session.FinishedAtUtc,
            Questions = session.Questions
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
                    IsReadOnly = true,
                    ExpectedAnswer = q.ExpectedAnswer,
                    UserAnswer = q.UserAnswer,
                    Status = q.Status
                }).ToList()
        };
    }
}
