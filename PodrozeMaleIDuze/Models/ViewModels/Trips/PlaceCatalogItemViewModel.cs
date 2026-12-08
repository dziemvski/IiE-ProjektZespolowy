namespace PodrozeMaleIDuze.Models.ViewModels.Trips;

public class PlaceCatalogItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string CityName { get; set; } = string.Empty;
    public bool IsSaved { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
}