
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace PodrozeMaleIDuze.Models.ViewModels.Places;

public class PlaceFormViewModel
{
    [Required(ErrorMessage = "Podaj nazwę miejsca.")]
    [StringLength(100)]
    [Display(Name = "Nazwa miejsca")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    [Display(Name = "Opis miejsca")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Podaj szerokość geograficzną.")]
    [Range(-90, 90)]
    [Display(Name = "Szerokość geograficzna")]
    public double? Latitude { get; set; }

    [Required(ErrorMessage = "Podaj długość geograficzną.")]
    [Range(-180, 180)]
    [Display(Name = "Długość geograficzna")]
    public double? Longitude { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Wybierz miasto.")]
    [Display(Name = "Miasto")]
    public int CityId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Wybierz kategorię.")]
    [Display(Name = "Kategoria")]
    public int CategoryId { get; set; }

    [ValidateNever]
    public List<SelectListItem> Cities { get; set; } = new();

    [ValidateNever]
    public List<SelectListItem> Categories { get; set; } = new();
}
