
namespace PodrozeMaleIDuze.Models.ViewModels.Places;

public class PlaceDetailsViewModel : PlaceMarkerViewModel
{
    public string? Desc { get; set; }

    public List<string> Images { get; set; } = new();
}
