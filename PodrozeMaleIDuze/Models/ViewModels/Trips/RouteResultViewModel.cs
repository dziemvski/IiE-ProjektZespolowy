namespace PodrozeMaleIDuze.Models.ViewModels.Trips;

public class RouteResultViewModel
{
    public double DistanceKm { get; set; }
    public int DurationMin { get; set; }

    public List<double> LegsKm { get; set; } = new();

    public List<double[]> Coordinates { get; set; } = new();
}