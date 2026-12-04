using System.ComponentModel.DataAnnotations;
using PodrozeMaleIDuze.Models.Validation;

namespace PodrozeMaleIDuze.Models.ViewModels.PasswordReset;

public class ResetPasswordViewModel
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Token { get; set; } = string.Empty;

    [Required(ErrorMessage = "Wpisz nowe hasło.")]
    [StringLength(64, MinimumLength = 8,
        ErrorMessage = "Hasło musi mieć od 8 do 64 znaków.")]
    [RegularExpression(ValidationPatterns.Password,
        ErrorMessage = "Hasło musi mieć 8–64 znaków, w tym małą literę, wielką literę i cyfrę.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nowe hasło")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Powtórz hasło.")]
    [Compare(nameof(Password), ErrorMessage = "Hasła nie są takie same.")]
    [DataType(DataType.Password)]
    [Display(Name = "Powtórz hasło")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
