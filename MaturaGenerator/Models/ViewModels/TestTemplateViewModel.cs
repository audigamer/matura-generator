using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MaturaGenerator.Models.ViewModels;

public class TestTemplateViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Полето „{0}“ е задължително.")]
    [MaxLength(150, ErrorMessage = "„{0}“ не може да бъде по-дълго от {1} символа.")]
    [Display(Name = "Заглавие на теста")]
    public string Title { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "„{0}“ не може да бъде по-дълго от {1} символа.")]
    [Display(Name = "Описание")]
    public string? Description { get; set; }

    [Range(1, 12, ErrorMessage = "„{0}“ трябва да бъде между {1} и {2}.")]
    [Display(Name = "Клас")]
    public int TargetGrade { get; set; } = 7;

    [Range(1, 180, ErrorMessage = "„{0}“ трябва да бъде между {1} и {2} минути.")]
    [Display(Name = "Време (минути)")]
    public int TimeLimitMinutes { get; set; } = 20;

    [Display(Name = "Задачи в теста (групи)")]
    public List<int> SelectedGroupIds { get; set; } = new();

    public List<SelectListItem> AvailableGroups { get; set; } = new();
}
