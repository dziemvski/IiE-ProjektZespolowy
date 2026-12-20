using Microsoft.EntityFrameworkCore;
using Npgsql;
using PodrozeMaleIDuze.Constants;
using PodrozeMaleIDuze.Data;
using PodrozeMaleIDuze.Models.ViewModels.Saved;
using SavedPlaceEntity = PodrozeMaleIDuze.Models.Entities.SavedPlace;

namespace PodrozeMaleIDuze.Services.SavedPlace;

public class SavedPlaceService(AppDbContext dbContext) : ISavedPlaceService
{
    public async Task<SavedPlacesViewModel> GetForUserAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var savedPlaces = await dbContext.SavedPlaces
            .AsNoTracking()
            .Where(saved => saved.UserId == userId)
            .OrderByDescending(saved => saved.SavedAt)
            .Select(saved => new SavedPlaceItemViewModel
            {
                PlaceId = saved.PlaceId,
                Name = saved.Place.Name,
                Description = saved.Place.Description,
                CityName = saved.Place.City.Name,
                CategoryName = saved.Place.Category.Name,
                ImageUrl = saved.Place.Images.OrderBy(image => image.Id)
                    .Select(image => image.FileName)
                    .FirstOrDefault(),
                IsVisited = saved.IsVisited,
                SavedAt = saved.SavedAt,
                VisitedAt = saved.VisitedAt
            }).ToListAsync(cancellationToken);

        foreach (var item in savedPlaces.Where(item => item.ImageUrl is not null))
            item.ImageUrl = UploadPaths.PlaceImageUrl(item.ImageUrl!);

        return new SavedPlacesViewModel
        {
            ToVisit = savedPlaces.Where(item => !item.IsVisited).ToList(),
            Visited = savedPlaces.Where(item => item.IsVisited).ToList()
        };
    }

    public async Task<bool> SaveAsync(string userId, int placeId, CancellationToken cancellationToken = default)
    {
        if (!await dbContext.Places.AnyAsync(place => place.Id == placeId, cancellationToken))
            return false;

        if (!await dbContext.SavedPlaces.AnyAsync(saved => saved.UserId == userId && saved.PlaceId == placeId,
                cancellationToken))
        {
            dbContext.SavedPlaces.Add(new SavedPlaceEntity { UserId = userId, PlaceId = placeId });
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                // Dwa żądania naraz (np. podwójne kliknięcie): drugie trafia na klucz (UserId, PlaceId),
                // który już istnieje. Miejsce jest zapisane, więc traktujemy to jako sukces.
            }
        }

        return true;
    }

    public async Task<bool> RemoveAsync(string userId, int placeId, CancellationToken cancellationToken = default)
    {
        var saved = await dbContext.SavedPlaces.FirstOrDefaultAsync(
            item => item.UserId == userId && item.PlaceId == placeId, cancellationToken);
        if (saved is not null)
        {
            dbContext.SavedPlaces.Remove(saved);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return saved is not null;
    }

    public async Task<bool> SetVisitedAsync(string userId, int placeId, bool isVisited,
        CancellationToken cancellationToken = default)
    {
        var saved = await dbContext.SavedPlaces.FirstOrDefaultAsync(
            item => item.UserId == userId && item.PlaceId == placeId, cancellationToken);
        if (saved is null)
            return false;

        saved.IsVisited = isVisited;
        saved.VisitedAt = isVisited ? DateTime.UtcNow : null;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<int>> GetSavedPlaceIdsAsync(string userId,
        CancellationToken cancellationToken = default) =>
        await dbContext.SavedPlaces.AsNoTracking()
            .Where(saved => saved.UserId == userId)
            .Select(saved => saved.PlaceId)
            .ToListAsync(cancellationToken);
}