using System.Security.Claims;

namespace PodrozeMaleIDuze.Services.PlaceImage;

public interface IPlaceImageService
{
    Task<PlaceImageOperationResult> UploadAsync(int placeId, IFormFile? file, ClaimsPrincipal user,
        CancellationToken cancellationToken = default);

    Task<PlaceImageOperationResult> DeleteAsync(int imageId, ClaimsPrincipal user,
        CancellationToken cancellationToken = default);
}