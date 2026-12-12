using System.ComponentModel.DataAnnotations;

namespace PodrozeMaleIDuze.Models.ViewModels.Places;

// Dane z formularza miejsca na mapie (wysyłane jako JSON do api/places).
public class PlaceFormViewModel
{
    [Required(ErrorMessage = "Podaj nazwę miejsca.")]
    [StringLength(100, ErrorMessage = "Nazwa może mieć maksymalnie {1} znaków.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Opis może mieć maksymalnie {1} znaków.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Podaj szerokość geograficzną.")]
    [Range(-90, 90, ErrorMessage = "Szerokość geograficzna musi być z zakresu od {1} do {2}.")]
    public double? Latitude { get; set; }

    [Required(ErrorMessage = "Podaj długość geograficzną.")]
    [Range(-180, 180, ErrorMessage = "Długość geograficzna musi być z zakresu od {1} do {2}.")]
    public double? Longitude { get; set; }

    [Required(ErrorMessage = "Wybierz miasto.")]
    public int? CityId { get; set; }

    [Required(ErrorMessage = "Wybierz kategorię.")]
    public int? CategoryId { get; set; }
}