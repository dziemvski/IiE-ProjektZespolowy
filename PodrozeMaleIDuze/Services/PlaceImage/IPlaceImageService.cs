using System.Security.Claims;

namespace PodrozeMaleIDuze.Services.PlaceImage;

public interface IPlaceImageService
{
    Task<PlaceImageOperationResult> UploadAsync(int placeId, IFormFile? file, ClaimsPrincipal user,
        CancellationToken cancellationToken = default);

    Task<PlaceImageOperationResult> DeleteAsync(int imageId, ClaimsPrincipal user,
        CancellationToken cancellationToken = default);

    // Kasuje z dysku pliki zdjęć, których wpisy w bazie zostały już usunięte (np. razem z miejscem).
    void DeleteFiles(IEnumerable<string> fileNames);
}