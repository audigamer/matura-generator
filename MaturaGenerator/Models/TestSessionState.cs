namespace MaturaGenerator.Models;

public class TestSessionState
{
    public object SyncLock { get; } = new();
    public Guid SessionId { get; init; } = Guid.NewGuid();
    public string UserId { get; init; } = string.Empty;
    public DateTimeOffset StartedAt { get; init; } = DateTimeOffset.UtcNow;
    public TimeSpan TimeLimit { get; init; }
    public List<TestProblemState> Problems { get; init; } = new();
    public int Score { get; set; }
    public int AnsweredCount { get; set; }
    public bool IsFinished { get; set; }
}

public class TestProblemState
{
    public int Index { get; init; }
    public int TemplateId { get; init; }
    public string Title { get; init; } = string.Empty;
    public int TargetGrade { get; init; }
    public string RenderedText { get; init; } = string.Empty;
    public decimal ExpectedAnswer { get; init; }
    public GeneratedAnswerInput AnswerInput { get; init; } = null!;
    public decimal? UserAnswer { get; set; }
    public bool? IsCorrect { get; set; }
    public bool IsAnswered => IsCorrect.HasValue;
}
