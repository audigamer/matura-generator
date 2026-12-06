using MaturaGenerator.Models.ViewModels;

namespace MaturaGenerator.Services;

public interface IMatchService
{
    Task JoinQueueAsync(string userId, string username, string connectionId);
    void LeaveQueue(string userId, string? connectionId = null);
    Task<MatchArenaViewModel?> GetArenaAsync(Guid matchId, string userId);
    Task<bool> SaveDraftAsync(Guid matchId, string userId, int problemIndex, decimal answer);
    Task<TestAnswerCheckResult> CheckProblemAsync(Guid matchId, string userId, int problemIndex, decimal answer);
    Task<TestFinishResult> FinishPlayerAsync(Guid matchId, string userId, bool timeExpired, IReadOnlyDictionary<int, decimal>? pendingDrafts = null);
}
