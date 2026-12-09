using Microsoft.EntityFrameworkCore;
using PodrozeMaleIDuze.Constants;
using PodrozeMaleIDuze.Data;
using PodrozeMaleIDuze.Models.Entities;
using PodrozeMaleIDuze.Models.ViewModels.Trips;
using PodrozeMaleIDuze.Services.Routing;
using EntityTrip = PodrozeMaleIDuze.Models.Entities.Trip;
using static PodrozeMaleIDuze.Services.Trip.ITripService;

namespace PodrozeMaleIDuze.Services.Trip;

public class TripService(AppDbContext context, IRoutingService routingService) : ITripService
{
    public const int MinPlacesInTrip = 2;
    public const int MaxPlacesInTrip = 25;

    public async Task<TripsViewModel> GetUserTripsAsync(string userId, string tab, int? selectedId)
    {
        var trips = await context.Trips
            .AsNoTracking()
            .Where(t => t.UserId == userId)
            .Include(t => t.TripPlaces).ThenInclude(tp => tp.Place).ThenInclude(p => p.City)
            .Include(t => t.TripPlaces).ThenInclude(tp => tp.Place).ThenInclude(p => p.Category)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

        var items = trips.Select(MapToItem).ToList();
        var doneTrips = items.Where(t => t.IsCompleted).ToList();

        return new TripsViewModel
        {
            ActiveTab = tab == TripsViewModel.DoneTab ? TripsViewModel.DoneTab : TripsViewModel.TodoTab,
            SelectedTripId = selectedId,
            TodoCount = items.Count - doneTrips.Count,
            DoneCount = doneTrips.Count,
            DoneKm = Math.Round(doneTrips.Sum(t => t.Km), 1),
            Trips = items
        };
    }

    public async Task<List<PlaceCatalogItemViewModel>> GetPlacesCatalogAsync(string userId)
    {
        var savedIds = await context.SavedPlaces
            .Where(sp => sp.UserId == userId)
            .Select(sp => sp.PlaceId)
            .ToListAsync();

        return await context.Places
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new PlaceCatalogItemViewModel
            {
                Id = p.Id,
                Name = p.Name,
                Category = p.Category.Name,
                CityName = p.City.Name,
                IsSaved = savedIds.Contains(p.Id),
                Latitude = p.Latitude,
                Longitude = p.Longitude
            })
            .ToListAsync();
    }

    public async Task<(TripSaveResult Result, int TripId)> CreateAsync(string userId, CreateTripViewModel model)
    {
        var points = await LoadPointsInOrderAsync(model.SelectedPlaceIds);

        if (points.Count < MinPlacesInTrip)
            return (TripSaveResult.NotEnoughPlaces, 0);
        if (points.Count > MaxPlacesInTrip)
            return (TripSaveResult.TooManyPlaces, 0);

        var route = await routingService.GetRouteAsync(
            points.Select(p => (p.Lat, p.Lng)).ToList(), RouteModes.Foot);

        var trip = new EntityTrip
        {
            Name = model.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            UserId = userId,
            DistanceKm = route?.DistanceKm,
            TripPlaces = points
                .Select((p, i) => new TripPlace { PlaceId = p.Id, OrderNumber = i + 1 })
                .ToList()
        };

        context.Trips.Add(trip);
        await context.SaveChangesAsync();

        return (TripSaveResult.Success, trip.Id);
    }

    public async Task<TripSaveResult> ToggleCompleteAsync(int tripId, string userId)
    {
        var trip = await context.Trips.FirstOrDefaultAsync(t => t.Id == tripId && t.UserId == userId);
        if (trip is null)
            return TripSaveResult.NotFound;

        trip.IsCompleted = !trip.IsCompleted;
        trip.CompletedAt = trip.IsCompleted ? DateTime.UtcNow : null;
        await context.SaveChangesAsync();

        return TripSaveResult.Success;
    }

    public async Task<(TripSaveResult Result, RouteResultViewModel? Route)> GetRouteAsync(List<int> placeIds,
        string mode)
    {
        var points = await LoadPointsInOrderAsync(placeIds);

        if (points.Count < MinPlacesInTrip)
            return (TripSaveResult.NotEnoughPlaces, null);
        if (points.Count > MaxPlacesInTrip)
            return (TripSaveResult.TooManyPlaces, null);

        var route = await routingService.GetRouteAsync(points.Select(p => (p.Lat, p.Lng)).ToList(), mode);
        return (TripSaveResult.Success, route);
    }

    private async Task<List<(int Id, double Lat, double Lng)>> LoadPointsInOrderAsync(IEnumerable<int> placeIds)
    {
        var ids = placeIds.Distinct().ToList();

        var found = await context.Places
            .Where(p => ids.Contains(p.Id))
            .Select(p => new { p.Id, p.Latitude, p.Longitude })
            .ToDictionaryAsync(p => p.Id);

        return ids
            .Where(found.ContainsKey)
            .Select(id => (id, found[id].Latitude, found[id].Longitude))
            .ToList();
    }

    private static TripItemViewModel MapToItem(EntityTrip trip)
    {
        var stops = trip.TripPlaces.OrderBy(tp => tp.OrderNumber).ToList();

        return new TripItemViewModel
        {
            Id = trip.Id,
            Name = trip.Name,
            City = stops.FirstOrDefault()?.Place.City.Name ?? string.Empty,
            Description = trip.Description ?? string.Empty,
            Km = trip.DistanceKm ?? 0,
            IsCompleted = trip.IsCompleted,
            DateLabel = trip.IsCompleted && trip.CompletedAt.HasValue
                ? $"Zrobiona {trip.CompletedAt.Value.ToLocalTime():dd.MM.yyyy}"
                : $"Utworzona {trip.CreatedAt.ToLocalTime():dd.MM.yyyy}",
            Stops = stops.Select(tp => new TripStopViewModel
            {
                PlaceId = tp.PlaceId,
                OrderNumber = tp.OrderNumber,
                Name = tp.Place.Name,
                Category = tp.Place.Category.Name,
                Latitude = tp.Place.Latitude,
                Longitude = tp.Place.Longitude
            }).ToList()
        };
    }
}