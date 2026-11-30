using System.ComponentModel.DataAnnotations;

namespace MaturaGenerator.Models.ViewModels;

public class RegisterViewModel
{
    [Required(ErrorMessage = "Полето „{0}“ е задължително.")]
    [StringLength(30, MinimumLength = 3, ErrorMessage = "„{0}“ трябва да бъде между {2} и {1} символа.")]
    [Display(Name = "Потребителско име")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Полето „{0}“ е задължително.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "„{0}“ трябва да бъде поне {2} символа.")]
    [DataType(DataType.Password)]
    [Display(Name = "Парола")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Полето „{0}“ е задължително.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Паролите не съвпадат.")]
    [Display(Name = "Потвърди парола")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
