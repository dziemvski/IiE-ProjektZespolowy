
namespace PodrozeMaleIDuze.Models.ViewModels.Places;

public class PlaceDetailsViewModel : PlaceMarkerViewModel
{
    public string? Desc { get; set; }

    public List<PlaceImageViewModel> Images { get; set; } = new();
}
