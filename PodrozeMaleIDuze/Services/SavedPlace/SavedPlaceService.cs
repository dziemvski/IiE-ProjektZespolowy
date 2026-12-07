using Microsoft.EntityFrameworkCore;
using PodrozeMaleIDuze.Data;
using PodrozeMaleIDuze.Models.ViewModels.Saved;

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
            .Include(saved => saved.Place)
                .ThenInclude(place => place.City)
            .Include(saved => saved.Place)
                .ThenInclude(place => place.Category)
            .Include(saved => saved.Place)
                .ThenInclude(place => place.Images)
            .OrderByDescending(saved => saved.SavedAt)
            .ToListAsync(cancellationToken);

        var items = savedPlaces.Select(saved => new SavedPlaceItemViewModel
        {
            PlaceId = saved.PlaceId,
            Name = saved.Place.Name,
            Description = saved.Place.Description,
            CityName = saved.Place.City.Name,
            CategoryName = saved.Place.Category.Name,
            ImageUrl = saved.Place.Images
                .OrderBy(image => image.Id)
                .Select(image => $"/uploads/places/{Uri.EscapeDataString(image.FileName)}")
                .FirstOrDefault(),
            IsVisited = saved.IsVisited,
            SavedAt = saved.SavedAt,
            VisitedAt = saved.VisitedAt
        }).ToList();

        return new SavedPlacesViewModel
        {
            ToVisit = items.Where(item => !item.IsVisited).ToList(),
            Visited = items.Where(item => item.IsVisited).ToList()
        };
    }
}
