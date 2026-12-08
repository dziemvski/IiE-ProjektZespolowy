namespace PodrozeMaleIDuze.Models.ViewModels.Trips;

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