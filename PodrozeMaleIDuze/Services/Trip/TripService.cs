using Microsoft.EntityFrameworkCore;
using PodrozeMaleIDuze.Data;
using PodrozeMaleIDuze.Models.Entities;
using PodrozeMaleIDuze.Models.ViewModels.Trips;
using EntityTrip = PodrozeMaleIDuze.Models.Entities.Trip;
using static PodrozeMaleIDuze.Services.Trip.ITripService;

namespace PodrozeMaleIDuze.Services.Trip;

public class TripService(AppDbContext context) : ITripService
{
    public const int MinPlacesInTrip = 2;

    // TODO (krok 6): pozycje na mapie i km liczyć z Latitude/Longitude miejsc.
    private static readonly (int X, int Y)[] TripMapPoints =
        [(120, 250), (250, 180), (330, 120), (470, 95), (520, 270)];

    private static readonly (int X, int Y)[] CatalogMapPoints =
        [(60, 260), (180, 160), (300, 160), (420, 60), (540, 260), (420, 360), (180, 260), (300, 360)];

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

        var places = await context.Places
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new { p.Id, p.Name, Category = p.Category.Name, City = p.City.Name })
            .ToListAsync();

        return places.Select((p, i) => new PlaceCatalogItemViewModel
        {
            Id = p.Id,
            Name = p.Name,
            Category = p.Category,
            CityName = p.City,
            IsSaved = savedIds.Contains(p.Id),
            MapX = CatalogMapPoints[i % CatalogMapPoints.Length].X,
            MapY = CatalogMapPoints[i % CatalogMapPoints.Length].Y
        }).ToList();
    }

    public async Task<(TripSaveResult Result, int TripId)> CreateAsync(string userId, CreateTripViewModel model)
    {
        // Najpierw usuwamy duplikaty i ID, których nie ma w bazie – serwer nie ufa danym z formularza.
        var requestedIds = model.SelectedPlaceIds.Distinct().ToList();

        var existingIds = await context.Places
            .Where(p => requestedIds.Contains(p.Id))
            .Select(p => p.Id)
            .ToListAsync();

        var placeIds = requestedIds.Where(existingIds.Contains).ToList();

        if (placeIds.Count < MinPlacesInTrip)
            return (TripSaveResult.NotEnoughPlaces, 0);

        var trip = new EntityTrip
        {
            Name = model.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            UserId = userId,
            TripPlaces = placeIds
                .Select((placeId, i) => new TripPlace { PlaceId = placeId, OrderNumber = i + 1 })
                .ToList()
        };

        // Jeden SaveChanges = trasa i jej miejsca zapisują się razem albo wcale.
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

    private static TripItemViewModel MapToItem(EntityTrip trip)
    {
        var stops = trip.TripPlaces.OrderBy(tp => tp.OrderNumber).ToList();

        return new TripItemViewModel
        {
            Id = trip.Id,
            Name = trip.Name,
            City = stops.FirstOrDefault()?.Place.City.Name ?? string.Empty,
            Description = trip.Description ?? string.Empty,
            Km = Math.Round(stops.Count * 1.4, 1), // TODO (krok 6): prawdziwy dystans
            IsCompleted = trip.IsCompleted,
            DateLabel = trip.IsCompleted && trip.CompletedAt.HasValue
                ? $"Zrobiona {trip.CompletedAt.Value.ToLocalTime():dd.MM.yyyy}"
                : $"Utworzona {trip.CreatedAt.ToLocalTime():dd.MM.yyyy}",
            Stops = stops.Select((tp, i) => new TripStopViewModel
            {
                OrderNumber = tp.OrderNumber,
                Name = tp.Place.Name,
                Category = tp.Place.Category.Name,
                MapX = TripMapPoints[i % TripMapPoints.Length].X,
                MapY = TripMapPoints[i % TripMapPoints.Length].Y
            }).ToList()
        };
    }
}