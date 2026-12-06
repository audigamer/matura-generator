using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MaturaGenerator.Models;

public enum MatchEndReason
{
    BothSubmitted = 0,
    InstantWinOpponentMistake = 1,
    GracePeriodExpired = 2,
    GlobalTimerExpired = 3
}

public class Match
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public int TestTemplateId { get; set; }

    [ForeignKey(nameof(TestTemplateId))]
    public virtual TestTemplate TestTemplate { get; set; } = null!;

    [Required]
    public string Player1Id { get; set; } = string.Empty;

    [ForeignKey(nameof(Player1Id))]
    public virtual ApplicationUser Player1 { get; set; } = null!;

    public string? Player2Id { get; set; }

    [ForeignKey(nameof(Player2Id))]
    public virtual ApplicationUser? Player2 { get; set; }

    public bool IsBotMatch { get; set; }

    public Guid Player1SessionId { get; set; }

    public Guid? Player2SessionId { get; set; }

    public string? WinnerId { get; set; }

    public bool IsDraw { get; set; }

    public MatchEndReason? EndReason { get; set; }

    public DateTimeOffset StartedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? EndedAtUtc { get; set; }
}
