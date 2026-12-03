using MaturaGenerator.Models.ViewModels;

namespace MaturaGenerator.Services;

public interface ITestService
{
    Task<TestViewModel?> StartTestAsync(int testTemplateId, string userId);
    bool SaveDraft(Guid sessionId, string userId, int problemIndex, decimal answer);
    TestAnswerCheckResult CheckProblem(Guid sessionId, string userId, int problemIndex, decimal userAnswer);
    TestFinishResult FinishTest(Guid sessionId, string userId, bool timeExpired, IReadOnlyDictionary<int, decimal>? pendingDrafts = null);
}
