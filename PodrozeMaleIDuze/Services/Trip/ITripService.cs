using PodrozeMaleIDuze.Models.ViewModels.Trips;

namespace PodrozeMaleIDuze.Services.Trip;

public interface ITripService
{
    public enum TripSaveResult
    {
        Success,
        NotEnoughPlaces,
        TooManyPlaces,
        NotFound
    }

    Task<TripsViewModel> GetUserTripsAsync(string userId, string tab, int? selectedId);
    Task<List<PlaceCatalogItemViewModel>> GetPlacesCatalogAsync(string userId);
    Task<(TripSaveResult Result, int TripId)> CreateAsync(string userId, CreateTripViewModel model);
    Task<TripSaveResult> ToggleCompleteAsync(int tripId, string userId);
    Task<(TripSaveResult Result, RouteResultViewModel? Route)> GetRouteAsync(List<int> placeIds, string mode);
}