
namespace PodrozeMaleIDuze.Models.ViewModels.Places;

public class PlaceMarkerViewModel
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public double Lat { get; set; }

    public double Lon { get; set; }

    public int CategoryId { get; set; }

    public string Category { get; set; } = string.Empty;

    public int CityId { get; set; }

    public string City { get; set; } = string.Empty;

    public string Region { get; set; } = string.Empty;
}
