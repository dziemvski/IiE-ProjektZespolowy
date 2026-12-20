using System.ComponentModel.DataAnnotations;

namespace PodrozeMaleIDuze.Models.ViewModels.Categories;

public class CategoryFormViewModel
{
    [Required(ErrorMessage = "Podaj nazwę kategorii.")]
    [StringLength(50, ErrorMessage = "Nazwa może mieć maksymalnie 50 znaków.")]
    [Display(Name = "Nazwa kategorii")]
    public string Name { get; set; } = string.Empty;
}