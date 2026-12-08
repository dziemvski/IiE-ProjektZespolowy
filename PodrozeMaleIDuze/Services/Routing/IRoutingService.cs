using PodrozeMaleIDuze.Models.ViewModels.Trips;

namespace PodrozeMaleIDuze.Services.Routing;

public interface IRoutingService
{
    Task<RouteResultViewModel?> GetRouteAsync(IReadOnlyList<(double Lat, double Lng)> points, string mode);
}