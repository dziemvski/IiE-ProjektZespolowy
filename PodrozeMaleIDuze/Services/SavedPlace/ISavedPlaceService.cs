using PodrozeMaleIDuze.Models.ViewModels.Saved;

namespace PodrozeMaleIDuze.Services.SavedPlace;

public interface ISavedPlaceService
{
    Task<SavedPlacesViewModel> GetForUserAsync(string userId, CancellationToken cancellationToken = default);
}
