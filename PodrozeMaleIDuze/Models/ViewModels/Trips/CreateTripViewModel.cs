using System.ComponentModel.DataAnnotations;

namespace PodrozeMaleIDuze.Models.ViewModels.Trips;

public class CreateTripViewModel
{
    [Required(ErrorMessage = "Podaj nazwę trasy.")]
    [MaxLength(100, ErrorMessage = "Nazwa trasy może mieć maksymalnie 100 znaków.")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500, ErrorMessage = "Opis może mieć maksymalnie 500 znaków.")]
    public string? Description { get; set; }

    [MinLength(2, ErrorMessage = "Trasa musi mieć co najmniej 2 miejsca.")]
    [MaxLength(25, ErrorMessage = "Trasa może mieć maksymalnie 25 miejsc.")]
    public List<int> SelectedPlaceIds { get; set; } = new();

    public List<PlaceCatalogItemViewModel> AvailablePlaces { get; set; } = new();
}