using Microsoft.AspNetCore.Http;

namespace PodrozeMaleIDuze.Services.PlaceImage;

public interface IPlaceImageService
{
    Task<PlaceImageOperationResult> UploadAsync(
        int placeId,
        IFormFile? file,
        bool isAdmin,
        int? managedCityId,
        CancellationToken cancellationToken = default);

    Task<PlaceImageOperationResult> DeleteAsync(
        int imageId,
        bool isAdmin,
        int? managedCityId,
        CancellationToken cancellationToken = default);
}
