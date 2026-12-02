using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MaturaGenerator.Models.ViewModels;

public class ProblemGroupViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Полето „{0}“ е задължително.")]
    [MaxLength(150, ErrorMessage = "„{0}“ не може да бъде по-дълго от {1} символа.")]
    [Display(Name = "Име на групата")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "„{0}“ не може да бъде по-дълго от {1} символа.")]
    [Display(Name = "Описание")]
    public string? Description { get; set; }

    [Range(1, 12, ErrorMessage = "„{0}“ трябва да бъде между {1} и {2}.")]
    [Display(Name = "Клас")]
    public int TargetGrade { get; set; } = 7;

    [Display(Name = "Шаблони в групата")]
    public List<int> SelectedTemplateIds { get; set; } = new();

    public List<SelectListItem> AvailableTemplates { get; set; } = new();
}
