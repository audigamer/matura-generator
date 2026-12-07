namespace MaturaGenerator.Models.ViewModels;

public class TestViewModel
{
    public int TestTemplateId { get; init; }
    public string Title { get; init; } = string.Empty;
    public Guid SessionId { get; init; }
    public int TotalTimeSeconds { get; init; }
    public int Score { get; init; }
    public List<TestProblemViewModel> Problems { get; init; } = new();
}

public class TestProblemViewModel
{
    public Guid SessionId { get; init; }
    public int Index { get; init; }
    public string Title { get; init; } = string.Empty;
    public int TargetGrade { get; init; }
    public string RenderedText { get; init; } = string.Empty;
    public GeneratedAnswerInput? AnswerInput { get; init; }
    public bool IsReadOnly { get; init; }
    public decimal? UserAnswer { get; init; }
    public decimal? ExpectedAnswer { get; init; }
    public QuestionStatus Status { get; init; } = QuestionStatus.Unchecked;
}

public class TestAnswerCheckResult
{
    public bool Success { get; init; }
    public bool IsCorrect { get; init; }
    public decimal? CorrectAnswer { get; init; }
    public int Score { get; init; }
    public int TotalProblems { get; init; }
    public int AnsweredCount { get; init; }
    public bool IsCompleted { get; init; }
    public bool TimeExpired { get; init; }
    public int ElapsedSeconds { get; init; }
    public string Message { get; init; } = string.Empty;
}

public class TestFinishResult
{
    public bool Success { get; init; }
    public int Score { get; init; }
    public int TotalProblems { get; init; }
    public int AnsweredCount { get; init; }
    public int ElapsedSeconds { get; init; }
    public bool TimeExpired { get; init; }
    public string Message { get; init; } = string.Empty;
    public List<TestProblemSummaryDto> Problems { get; init; } = new();
}

public class TestProblemSummaryDto
{
    public int Index { get; init; }
    public bool IsAnswered { get; init; }
    public bool IsCorrect { get; init; }
    public decimal CorrectAnswer { get; init; }
    public decimal? UserAnswer { get; init; }
}

public class TestHistoryItemViewModel
{
    public Guid SessionId { get; init; }
    public int TestTemplateId { get; init; }
    public string Title { get; init; } = string.Empty;
    public int TargetGrade { get; init; }
    public int Score { get; init; }
    public int TotalQuestions { get; init; }
    public int AnsweredCount { get; init; }
    public TestSessionStatus Status { get; init; }
    public DateTimeOffset StartedAtUtc { get; init; }
    public DateTimeOffset? FinishedAtUtc { get; init; }
}

public class TestDetailsViewModel
{
    public Guid SessionId { get; init; }
    public int TestTemplateId { get; init; }
    public string Title { get; init; } = string.Empty;
    public int Score { get; init; }
    public int TotalQuestions { get; init; }
    public TestSessionStatus Status { get; init; }
    public DateTimeOffset StartedAtUtc { get; init; }
    public DateTimeOffset? FinishedAtUtc { get; init; }
    public List<TestProblemViewModel> Questions { get; init; } = new();
}
