namespace PodrozeMaleIDuze.Models.ViewModels.Trips;

public class TripStopViewModel
{
    public int PlaceId { get; set; }
    public int OrderNumber { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;

    public double Latitude { get; set; }
    public double Longitude { get; set; }
}