using MaturaGenerator.Models;

namespace MaturaGenerator.Models.ViewModels;

public class MatchArenaViewModel
{
    public Guid MatchId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string CurrentUserId { get; init; } = string.Empty;
    public string OpponentName { get; init; } = string.Empty;
    public bool IsBotMatch { get; init; }
    public int TotalTimeSeconds { get; init; }
    public int RemainingSeconds { get; init; }
    public int MyScore { get; init; }
    public int MyAnsweredCount { get; init; }
    public int OpponentScore { get; init; }
    public int OpponentAnsweredCount { get; init; }
    public int TotalQuestions { get; init; }
    public bool IsMatchEnded { get; init; }
    public bool GracePeriodActive { get; init; }
    public int GraceRemainingSeconds { get; init; }
    public List<TestProblemViewModel> Problems { get; init; } = new();
}

public class MatchEndedPayload
{
    public Guid MatchId { get; init; }
    public string? WinnerId { get; init; }
    public bool IsDraw { get; init; }
    public MatchEndReason EndReason { get; init; }
    public int TotalQuestions { get; init; }
    public string Player1Id { get; init; } = string.Empty;
    public string Player1Name { get; init; } = string.Empty;
    public int Player1Score { get; init; }
    public string Player2Id { get; init; } = string.Empty;
    public string Player2Name { get; init; } = string.Empty;
    public int Player2Score { get; init; }
}
