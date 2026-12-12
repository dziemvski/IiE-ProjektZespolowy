
using PodrozeMaleIDuze.Models.ViewModels.Places;

namespace PodrozeMaleIDuze.Services.Place;

public interface IPlaceService
{
    Task<IReadOnlyList<PlaceMarkerViewModel>> GetAllAsync(
        int? categoryId = null,
        int? cityId = null,
        string? q = null);

    Task<PlaceDetailsViewModel?> GetByIdAsync(int id);

    Task<bool> CanManageCityAsync(string userId, int cityId);

    Task PopulateFormOptionsAsync(
        PlaceFormViewModel model, string userId);

    Task<PlaceCreateResult> CreateAsync(
        PlaceFormViewModel model, string userId);

    Task<PlaceEditResult> EditAsync(
        int id, PlaceFormViewModel model, string userId);

    Task<PlaceDeleteResult> DeleteAsync(
        int id, string userId);

    public enum PlaceCreateResult
    {
        Success,
        Forbidden,
        InvalidCity,
        InvalidCategory,
        InvalidData
    }

    public enum PlaceEditResult
    {
        Success,
        NotFound,
        Forbidden,
        InvalidCity,
        InvalidCategory,
        InvalidData
    }

    public enum PlaceDeleteResult
    {
        Success,
        NotFound,
        Forbidden
    }
}
