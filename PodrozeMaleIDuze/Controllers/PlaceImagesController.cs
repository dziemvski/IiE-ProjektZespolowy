using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PodrozeMaleIDuze.Constants;
using PodrozeMaleIDuze.Services.PlaceImage;

namespace PodrozeMaleIDuze.Controllers;

[Authorize(Roles = Roles.Admin + "," + Roles.CityAdmin)]
[Route("api/place-images")]
public class PlaceImagesController(IPlaceImageService placeImageService) : Controller
{
    [HttpPost("{placeId:int}/upload")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(int placeId, IFormFile? file, CancellationToken cancellationToken)
    {
        var result = await placeImageService.UploadAsync(placeId, file, User, cancellationToken);

        return result.Status == PlaceImageOperationStatus.Success
            ? Ok(result.Image)
            : ToErrorResult(result.Status);
    }

    [HttpDelete("{imageId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int imageId, CancellationToken cancellationToken)
    {
        var result = await placeImageService.DeleteAsync(imageId, User, cancellationToken);

        return result.Status == PlaceImageOperationStatus.Success
            ? NoContent()
            : ToErrorResult(result.Status);
    }

    private IActionResult ToErrorResult(PlaceImageOperationStatus status) => status switch
    {
        PlaceImageOperationStatus.PlaceNotFound => NotFound(new { error = "Nie znaleziono miejsca." }),
        PlaceImageOperationStatus.ImageNotFound => NotFound(new { error = "Nie znaleziono zdjęcia." }),
        PlaceImageOperationStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden,
            new { error = "Nie masz uprawnień do tego miejsca." }),
        PlaceImageOperationStatus.EmptyFile => BadRequest(new { error = "Wybierz zdjęcie do wysłania." }),
        PlaceImageOperationStatus.FileTooLarge => BadRequest(new { error = "Zdjęcie może mieć maksymalnie 5 MB." }),
        PlaceImageOperationStatus.UnsupportedFileType => BadRequest(new
            { error = "Dozwolone są pliki JPG, PNG i WebP." }),
        _ => BadRequest(new { error = "Nie udało się przetworzyć zdjęcia." })
    };
}