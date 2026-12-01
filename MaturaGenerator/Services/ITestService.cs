using MaturaGenerator.Models.ViewModels;

namespace MaturaGenerator.Services;

public interface ITestService
{
    Task<TestViewModel> StartTestAsync(string userId);
    TestAnswerCheckResult CheckProblem(Guid sessionId, string userId, int problemIndex, decimal userAnswer);
}
