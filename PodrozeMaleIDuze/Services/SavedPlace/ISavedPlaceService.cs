using PodrozeMaleIDuze.Models.ViewModels.Saved;

namespace PodrozeMaleIDuze.Services.SavedPlace;

public interface ISavedPlaceService
{
    Task<SavedPlacesViewModel> GetForUserAsync(string userId, CancellationToken cancellationToken = default);
    Task<bool> SaveAsync(string userId, int placeId, CancellationToken cancellationToken = default);
    Task<bool> RemoveAsync(string userId, int placeId, CancellationToken cancellationToken = default);
    Task<bool> SetVisitedAsync(string userId, int placeId, bool isVisited, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<int>> GetSavedPlaceIdsAsync(string userId, CancellationToken cancellationToken = default);
}
