using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MaturaGenerator.Models;

public enum TestSessionStatus
{
    InProgress = 0,
    Completed = 1,
    Expired = 2
}

public enum QuestionStatus
{
    Unchecked = 0,
    Correct = 1,
    Incorrect = 2
}

public class TestSession
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public string UserId { get; set; } = string.Empty;

    [ForeignKey(nameof(UserId))]
    public virtual ApplicationUser User { get; set; } = null!;

    public int TestTemplateId { get; set; }

    [ForeignKey(nameof(TestTemplateId))]
    public virtual TestTemplate TestTemplate { get; set; } = null!;

    public Guid? MatchId { get; set; }

    public DateTimeOffset StartedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset ExpiresAtUtc { get; set; }

    public DateTimeOffset? FinishedAtUtc { get; set; }

    public TestSessionStatus Status { get; set; } = TestSessionStatus.InProgress;

    public int Score { get; set; }

    public int AnsweredCount { get; set; }

    public int TotalQuestions { get; set; }

    public virtual ICollection<TestSessionQuestion> Questions { get; set; } = new List<TestSessionQuestion>();
}

public class TestSessionQuestion
{
    [Key]
    public int Id { get; set; }

    [Required]
    public Guid TestSessionId { get; set; }

    [ForeignKey(nameof(TestSessionId))]
    public virtual TestSession TestSession { get; set; } = null!;

    public int OrderIndex { get; set; }

    public int ProblemTemplateId { get; set; }

    [ForeignKey(nameof(ProblemTemplateId))]
    public virtual ProblemTemplate ProblemTemplate { get; set; } = null!;

    [Required]
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    public int TargetGrade { get; set; }

    [Required]
    [MaxLength(4000)]
    public string RenderedText { get; set; } = string.Empty;

    [Required]
    public string AnswerInputJson { get; set; } = string.Empty;

    public decimal ExpectedAnswer { get; set; }

    public decimal? UserAnswer { get; set; }

    public QuestionStatus Status { get; set; } = QuestionStatus.Unchecked;

    public DateTimeOffset? AnsweredAtUtc { get; set; }

    [NotMapped]
    public bool IsAnswered => Status != QuestionStatus.Unchecked;
}
