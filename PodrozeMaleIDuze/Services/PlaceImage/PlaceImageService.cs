using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PodrozeMaleIDuze.Constants;
using PodrozeMaleIDuze.Data;
using PodrozeMaleIDuze.Models.Entities;
using PodrozeMaleIDuze.Models.ViewModels.Places;
using PlaceImageEntity = PodrozeMaleIDuze.Models.Entities.PlaceImage;

namespace PodrozeMaleIDuze.Services.PlaceImage;

public class PlaceImageService(
    AppDbContext dbContext,
    IWebHostEnvironment environment,
    UserManager<ApplicationUser> userManager,
    ILogger<PlaceImageService> logger) : IPlaceImageService
{
    private const long MaxFileSize = 5 * 1024 * 1024;

    public async Task<PlaceImageOperationResult> UploadAsync(
        int placeId,
        IFormFile? file,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default)
    {
        var place = await dbContext.Places
            .AsNoTracking()
            .Where(item => item.Id == placeId)
            .Select(item => new { item.Id, item.CityId })
            .FirstOrDefaultAsync(cancellationToken);

        if (place is null)
            return new PlaceImageOperationResult(PlaceImageOperationStatus.PlaceNotFound);

        if (!await CanManagePlaceAsync(user, place.CityId))
            return new PlaceImageOperationResult(PlaceImageOperationStatus.Forbidden);

        if (file is null || file.Length == 0)
            return new PlaceImageOperationResult(PlaceImageOperationStatus.EmptyFile);

        if (file.Length > MaxFileSize)
            return new PlaceImageOperationResult(PlaceImageOperationStatus.FileTooLarge);

        var extension = GetAllowedExtension(file.ContentType);
        if (extension is null || !await HasMatchingSignatureAsync(file, file.ContentType, cancellationToken))
            return new PlaceImageOperationResult(PlaceImageOperationStatus.UnsupportedFileType);

        var uploadDirectory = Path.Combine(GetWebRootPath(), UploadPaths.PlaceImagesFolder);
        Directory.CreateDirectory(uploadDirectory);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(uploadDirectory, fileName);
        var image = new PlaceImageEntity
        {
            FileName = fileName,
            OriginalName = GetSafeOriginalName(file.FileName),
            PlaceId = placeId
        };

        try
        {
            await using (var destination =
                         new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                await file.CopyToAsync(destination, cancellationToken);

            dbContext.PlaceImages.Add(image);
            await dbContext.SaveChangesAsync(cancellationToken);

            return new PlaceImageOperationResult(PlaceImageOperationStatus.Success, new PlaceImageViewModel
            {
                Id = image.Id,
                Url = UploadPaths.PlaceImageUrl(image.FileName),
                OriginalName = image.OriginalName
            });
        }
        catch
        {
            if (File.Exists(fullPath))
                File.Delete(fullPath);

            throw;
        }
    }

    public async Task<PlaceImageOperationResult> DeleteAsync(
        int imageId,
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default)
    {
        var image = await dbContext.PlaceImages
            .Include(item => item.Place)
            .FirstOrDefaultAsync(item => item.Id == imageId, cancellationToken);

        if (image is null)
            return new PlaceImageOperationResult(PlaceImageOperationStatus.ImageNotFound);

        if (!await CanManagePlaceAsync(user, image.Place.CityId))
            return new PlaceImageOperationResult(PlaceImageOperationStatus.Forbidden);

        var safeFileName = Path.GetFileName(image.FileName);
        if (string.IsNullOrWhiteSpace(safeFileName) || safeFileName != image.FileName)
            return new PlaceImageOperationResult(PlaceImageOperationStatus.ImageNotFound);

        var fullPath = Path.Combine(GetWebRootPath(), UploadPaths.PlaceImagesFolder, safeFileName);
        string? pendingDeletePath = null;

        if (File.Exists(fullPath))
        {
            pendingDeletePath = $"{fullPath}.delete-{Guid.NewGuid():N}";
            File.Move(fullPath, pendingDeletePath);
        }

        dbContext.PlaceImages.Remove(image);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            if (pendingDeletePath is not null && File.Exists(pendingDeletePath))
                File.Move(pendingDeletePath, fullPath);

            throw;
        }

        // Wpis w bazie jest już usunięty, więc błąd przy kasowaniu pliku nie może zwrócić błędu użytkownikowi.
        if (pendingDeletePath is not null)
            TryDeleteFile(pendingDeletePath);

        return new PlaceImageOperationResult(PlaceImageOperationStatus.Success);
    }

    public void DeleteFiles(IEnumerable<string> fileNames)
    {
        foreach (var fileName in fileNames)
        {
            var safeFileName = Path.GetFileName(fileName);
            if (string.IsNullOrWhiteSpace(safeFileName) || safeFileName != fileName)
                continue;

            TryDeleteFile(Path.Combine(GetWebRootPath(), UploadPaths.PlaceImagesFolder, safeFileName));
        }
    }

    private void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Nie udało się usunąć pliku zdjęcia {Path}", path);
        }
    }

    private string GetWebRootPath() => environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");

    private async Task<bool> CanManagePlaceAsync(ClaimsPrincipal user, int cityId)
    {
        if (user.IsInRole(Roles.Admin))
            return true;

        if (!user.IsInRole(Roles.CityAdmin))
            return false;

        var userId = userManager.GetUserId(user);
        var managedCityId = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.ManagedCityId)
            .FirstOrDefaultAsync();

        return managedCityId == cityId;
    }

    private static string? GetAllowedExtension(string? contentType) => contentType?.ToLowerInvariant() switch
    {
        "image/jpeg" => ".jpg",
        "image/png" => ".png",
        "image/webp" => ".webp",
        _ => null
    };

    private static async Task<bool> HasMatchingSignatureAsync(
        IFormFile file,
        string? contentType,
        CancellationToken cancellationToken)
    {
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var bytesRead = await stream.ReadAsync(header.AsMemory(), cancellationToken);

        return contentType?.ToLowerInvariant() switch
        {
            "image/jpeg" => bytesRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            "image/png" => bytesRead >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[]
                { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            "image/webp" => bytesRead >= 12 &&
                            header.AsSpan(0, 4).SequenceEqual("RIFF"u8) &&
                            header.AsSpan(8, 4).SequenceEqual("WEBP"u8),
            _ => false
        };
    }

    private static string GetSafeOriginalName(string? originalName)
    {
        var fileName = Path.GetFileName((originalName ?? string.Empty).Replace('\\', '/'));
        if (string.IsNullOrWhiteSpace(fileName))
            fileName = "zdjecie";

        return fileName.Length <= 255 ? fileName : fileName[..255];
    }
}