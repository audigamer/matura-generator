using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MaturaGenerator.Models;

public class TestTemplate
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    [Range(1, 12)]
    public int TargetGrade { get; set; } = 7;

    [Range(1, 180)]
    public int TimeLimitMinutes { get; set; } = 20;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual ICollection<TestSlot> Slots { get; set; } = new List<TestSlot>();
}

public class TestSlot
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int TestTemplateId { get; set; }

    [ForeignKey(nameof(TestTemplateId))]
    public virtual TestTemplate TestTemplate { get; set; } = null!;

    public int OrderIndex { get; set; }

    [Required]
    public int ProblemGroupId { get; set; }

    [ForeignKey(nameof(ProblemGroupId))]
    public virtual ProblemGroup ProblemGroup { get; set; } = null!;
}
