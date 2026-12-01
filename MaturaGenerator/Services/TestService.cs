using MaturaGenerator.Models;
using MaturaGenerator.Models.ViewModels;
using Microsoft.Extensions.Caching.Memory;

namespace MaturaGenerator.Services;

public class TestService(
    IProblemTemplateService templateService,
    IProblemGeneratorService problemGenerator,
    IMemoryCache cache) : ITestService
{
    private const int SecondsPerProblem = 120;
    private const decimal PrecisionTolerance = 0.01m;

    private static string GetCacheKey(Guid sessionId) => $"test_session_{sessionId}";

    public async Task<TestViewModel> StartTestAsync(string userId)
    {
        var templates = await templateService.GetAllTemplatesWithDetailsAsync();
        var generatedProblems = new List<TestProblemState>();

        foreach (var template in templates)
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
            }
            catch (ProblemGenerationException)
            {
                // Skip templates that fail to generate so the rest of the test still starts
            }
        }

        var sessionId = Guid.NewGuid();
        var totalSeconds = Math.Max(SecondsPerProblem, generatedProblems.Count * SecondsPerProblem);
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

            if (elapsed > state.TimeLimit)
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
                return new TestAnswerCheckResult
                {
                    Success = true,
                    IsCorrect = problem.IsCorrect,
                    CorrectAnswer = problem.ExpectedAnswer,
                    Score = state.Score,
                    TotalProblems = state.Problems.Count,
                    AnsweredCount = state.AnsweredCount,
                    IsCompleted = state.AnsweredCount >= state.Problems.Count,
                    ElapsedSeconds = elapsedSeconds,
                    Message = problem.IsCorrect
                        ? "Тази задача вече е решена вярно."
                        : $"Тази задача вече е оценена. Верният отговор беше {problem.ExpectedAnswer}."
                };
            }

            bool isCorrect = Math.Abs(problem.ExpectedAnswer - userAnswer) < PrecisionTolerance;
            problem.IsAnswered = true;
            problem.IsCorrect = isCorrect;
            problem.UserAnswer = userAnswer;

            state.AnsweredCount++;
            if (isCorrect)
            {
                state.Score++;
            }

            bool isCompleted = state.AnsweredCount >= state.Problems.Count;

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
}
