using System.ComponentModel.DataAnnotations;
using PodrozeMaleIDuze.Models.Validation;

namespace PodrozeMaleIDuze.Models.ViewModels.AdminPanel;

public class ResetUserPasswordViewModel
{
    [Required(ErrorMessage = "Wpisz nowe hasło.")]
    [RegularExpression(ValidationPatterns.Password,
        ErrorMessage = "Hasło musi mieć 8–64 znaków, małą literę, wielką literę i cyfrę.")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;
}
