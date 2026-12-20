using System.ComponentModel.DataAnnotations;
using PodrozeMaleIDuze.Constants;

namespace PodrozeMaleIDuze.Models.ViewModels.Trips;

public class RouteRequestViewModel
{
    [MinLength(2)] [MaxLength(25)] public List<int> PlaceIds { get; set; } = new();

    [Required] public string Mode { get; set; } = RouteModes.Foot;
}