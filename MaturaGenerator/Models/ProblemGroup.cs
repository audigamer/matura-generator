using System.ComponentModel.DataAnnotations;

namespace MaturaGenerator.Models;

public class ProblemGroup
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    [Range(1, 12)]
    public int TargetGrade { get; set; } = 7;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual ICollection<ProblemTemplate> Templates { get; set; } = new List<ProblemTemplate>();
}
