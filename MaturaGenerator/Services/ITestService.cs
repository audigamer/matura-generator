using MaturaGenerator.Models.ViewModels;

namespace MaturaGenerator.Services;

public interface ITestService
{
    Task<TestViewModel?> StartTestAsync(int testTemplateId, string userId);
    Task<bool> SaveDraftAsync(Guid sessionId, string userId, int problemIndex, decimal answer);
    Task<TestAnswerCheckResult> CheckProblemAsync(Guid sessionId, string userId, int problemIndex, decimal userAnswer);
    Task<TestFinishResult> FinishTestAsync(Guid sessionId, string userId, bool timeExpired, IReadOnlyDictionary<int, decimal>? pendingDrafts = null);
    Task<List<TestHistoryItemViewModel>> GetUserHistoryAsync(string userId);
    Task<PagedResult<TestHistoryItemViewModel>> GetPagedUserHistoryAsync(string userId, ListFilterQuery filter);
    Task<TestDetailsViewModel?> GetSessionDetailsAsync(Guid sessionId, string userId);
}
