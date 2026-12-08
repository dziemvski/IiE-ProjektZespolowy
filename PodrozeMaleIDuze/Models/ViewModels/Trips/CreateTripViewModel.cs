using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace PodrozeMaleIDuze.Models.ViewModels.Trips
{
    public class CreateTripViewModel
    {
        [Required(ErrorMessage = "Podaj nazwę trasy (maks. 100 znaków).")]
        [MaxLength(100, ErrorMessage = "Nazwa trasy może mieć maksymalnie 100 znaków.")]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500, ErrorMessage = "Opis może mieć maksymalnie 500 znaków.")]
        public string? Description { get; set; }
        
        public List<int> SelectedPlaceIds { get; set; } = new();
        public List<PlaceCatalogItemViewModel> AvailablePlaces { get; set; } = new();
    }

    public class PlaceCatalogItemViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string CityName { get; set; } = string.Empty;
        public bool IsSaved { get; set; }
        public int MapX { get; set; }
        public int MapY { get; set; }
    }
}