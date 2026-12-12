using System.Security.Claims;
using PodrozeMaleIDuze.Models.ViewModels.Places;

namespace PodrozeMaleIDuze.Services.Place;

public interface IPlaceService
{
    public enum PlaceCreateResult
    {
        Success,
        Forbidden,
        InvalidCity,
        InvalidCategory
    }

    public enum PlaceEditResult
    {
        Success,
        NotFound,
        Forbidden,
        InvalidCity,
        InvalidCategory
    }

    public enum PlaceDeleteResult
    {
        Success,
        NotFound,
        Forbidden
    }

    Task<IReadOnlyList<PlaceMarkerViewModel>> GetAllAsync(
        int? categoryId = null,
        int? cityId = null,
        string? q = null);

    Task<PlaceDetailsViewModel?> GetByIdAsync(int id);

    Task<bool> CanManageCityAsync(ClaimsPrincipal user, int cityId);

    Task<(PlaceCreateResult Result, int? PlaceId)> CreateAsync(
        PlaceFormViewModel model, ClaimsPrincipal user);

    Task<PlaceEditResult> EditAsync(
        int id, PlaceFormViewModel model, ClaimsPrincipal user);

    Task<PlaceDeleteResult> DeleteAsync(int id, ClaimsPrincipal user);
}