using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PodrozeMaleIDuze.Constants;
using PodrozeMaleIDuze.Models.Entities;
using PodrozeMaleIDuze.Services.PlaceImage;

namespace PodrozeMaleIDuze.Controllers;

[Authorize(Roles = Roles.Admin + "," + Roles.CityAdmin)]
[Route("Places")]
public class PlaceImagesController(
    IPlaceImageService placeImageService,
    UserManager<ApplicationUser> userManager) : Controller
{
    [HttpPost("{placeId:int}/Images/Upload")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(int placeId, IFormFile? file, CancellationToken cancellationToken)
    {
        var result = await placeImageService.UploadAsync(
            placeId,
            file,
            User.IsInRole(Roles.Admin),
            await GetManagedCityIdAsync(),
            cancellationToken);

        if (result.Status != PlaceImageOperationStatus.Success)
            return ToErrorResult(result.Status);

        var image = result.Image!;
        return Ok(new
        {
            image.Id,
            image.OriginalName,
            image.FileName,
            Url = Url.Content($"~/uploads/places/{Uri.EscapeDataString(image.FileName)}")
        });
    }

    [HttpPost("Images/Delete/{imageId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int imageId, CancellationToken cancellationToken)
    {
        var result = await placeImageService.DeleteAsync(
            imageId,
            User.IsInRole(Roles.Admin),
            await GetManagedCityIdAsync(),
            cancellationToken);

        if (result.Status != PlaceImageOperationStatus.Success)
            return ToErrorResult(result.Status);

        return NoContent();
    }

    private async Task<int?> GetManagedCityIdAsync()
    {
        if (!User.IsInRole(Roles.CityAdmin))
            return null;

        var userId = userManager.GetUserId(User);
        if (userId is null)
            return null;

        var user = await userManager.FindByIdAsync(userId);
        return user?.ManagedCityId;
    }

    private IActionResult ToErrorResult(PlaceImageOperationStatus status) => status switch
    {
        PlaceImageOperationStatus.PlaceNotFound => StatusCode(StatusCodes.Status404NotFound, new { error = "Nie znaleziono miejsca." }),
        PlaceImageOperationStatus.ImageNotFound => StatusCode(StatusCodes.Status404NotFound, new { error = "Nie znaleziono zdjęcia." }),
        PlaceImageOperationStatus.Forbidden => StatusCode(StatusCodes.Status403Forbidden, new { error = "Nie masz uprawnień do tego miejsca." }),
        PlaceImageOperationStatus.EmptyFile => BadRequest(new { error = "Wybierz zdjęcie do wysłania." }),
        PlaceImageOperationStatus.FileTooLarge => BadRequest(new { error = "Zdjęcie może mieć maksymalnie 5 MB." }),
        PlaceImageOperationStatus.UnsupportedFileType => BadRequest(new { error = "Dozwolone są pliki JPG, PNG i WebP." }),
        _ => BadRequest(new { error = "Nie udało się przetworzyć zdjęcia." })
    };
}
