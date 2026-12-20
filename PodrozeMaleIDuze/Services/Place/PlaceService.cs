using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PodrozeMaleIDuze.Constants;
using PodrozeMaleIDuze.Data;
using PodrozeMaleIDuze.Models.Entities;
using PodrozeMaleIDuze.Models.ViewModels.Places;
using PodrozeMaleIDuze.Services.PlaceImage;
using EntityPlace = PodrozeMaleIDuze.Models.Entities.Place;
using static PodrozeMaleIDuze.Services.Place.IPlaceService;

namespace PodrozeMaleIDuze.Services.Place;

public class PlaceService(
    AppDbContext context,
    UserManager<ApplicationUser> userManager,
    IPlaceImageService placeImageService) : IPlaceService
{
    // Uprawnienia użytkownika do zarządzania miejscami:
    // Admin – wszystkie miasta, CityAdmin – tylko swoje miasto.
    private record PlaceAccess(bool IsAdmin, int? ManagedCityId)
    {
        public bool CanManage(int cityId) => IsAdmin || ManagedCityId == cityId;
    }

    public async Task<IReadOnlyList<PlaceMarkerViewModel>> GetAllAsync(
        int? categoryId = null,
        int? cityId = null,
        string? q = null)
    {
        var query = context.Places.AsNoTracking();

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        if (cityId.HasValue)
        {
            query = query.Where(p => p.CityId == cityId.Value);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            // ILIKE w PostgreSQL – wyszukiwanie bez rozróżniania wielkości liter.
            var pattern = $"%{q.Trim()}%";

            query = query.Where(p =>
                EF.Functions.ILike(p.Name, pattern) ||
                (p.Description != null && EF.Functions.ILike(p.Description, pattern)) ||
                EF.Functions.ILike(p.City.Name, pattern) ||
                EF.Functions.ILike(p.Category.Name, pattern));
        }

        return await query
            .OrderBy(p => p.Name)
            .Select(p => new PlaceMarkerViewModel
            {
                Id = p.Id,
                Name = p.Name,
                Lat = p.Latitude,
                Lon = p.Longitude,
                CategoryId = p.CategoryId,
                Category = p.Category.Name,
                CityId = p.CityId,
                City = p.City.Name,
                Region = p.City.Region
            })
            .ToListAsync();
    }

    public async Task<PlaceDetailsViewModel?> GetByIdAsync(int id)
    {
        return await context.Places
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new PlaceDetailsViewModel
            {
                Id = p.Id,
                Name = p.Name,
                Desc = p.Description,
                Lat = p.Latitude,
                Lon = p.Longitude,
                CategoryId = p.CategoryId,
                Category = p.Category.Name,
                CityId = p.CityId,
                City = p.City.Name,
                Region = p.City.Region,
                Images = p.Images
                    .OrderBy(i => i.Id)
                    .Select(i => new PlaceImageViewModel
                    {
                        Id = i.Id,
                        Url = "/uploads/places/" + i.FileName,
                        OriginalName = i.OriginalName
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();
    }

    public async Task<bool> CanManageCityAsync(ClaimsPrincipal user, int cityId)
    {
        var access = await GetAccessAsync(user);

        return access.CanManage(cityId);
    }

    public async Task<(PlaceCreateResult Result, int? PlaceId)> CreateAsync(
        PlaceFormViewModel model, ClaimsPrincipal user)
    {
        var cityId = model.CityId!.Value;
        var categoryId = model.CategoryId!.Value;

        var access = await GetAccessAsync(user);

        if (!access.CanManage(cityId))
        {
            return (PlaceCreateResult.Forbidden, null);
        }

        if (!await context.Cities.AnyAsync(c => c.Id == cityId))
        {
            return (PlaceCreateResult.InvalidCity, null);
        }

        if (!await context.Categories.AnyAsync(c => c.Id == categoryId))
        {
            return (PlaceCreateResult.InvalidCategory, null);
        }

        var place = new EntityPlace
        {
            Name = model.Name.Trim(),
            Description = model.Description?.Trim(),
            Latitude = model.Latitude!.Value,
            Longitude = model.Longitude!.Value,
            CityId = cityId,
            CategoryId = categoryId,
            CreatedByUserId = userManager.GetUserId(user)!,
            CreatedAt = DateTime.UtcNow
        };

        context.Places.Add(place);

        await context.SaveChangesAsync();

        return (PlaceCreateResult.Success, place.Id);
    }

    public async Task<PlaceEditResult> EditAsync(
        int id, PlaceFormViewModel model, ClaimsPrincipal user)
    {
        var place = await context.Places.FirstOrDefaultAsync(p => p.Id == id);

        if (place is null)
        {
            return PlaceEditResult.NotFound;
        }

        var cityId = model.CityId!.Value;
        var categoryId = model.CategoryId!.Value;

        var access = await GetAccessAsync(user);

        // Uprawnienia do obecnego miasta miejsca i do miasta wybranego w formularzu,
        // żeby CityAdmin nie przeniósł miejsca do cudzego miasta.
        if (!access.CanManage(place.CityId) || !access.CanManage(cityId))
        {
            return PlaceEditResult.Forbidden;
        }

        if (!await context.Cities.AnyAsync(c => c.Id == cityId))
        {
            return PlaceEditResult.InvalidCity;
        }

        if (!await context.Categories.AnyAsync(c => c.Id == categoryId))
        {
            return PlaceEditResult.InvalidCategory;
        }

        place.Name = model.Name.Trim();
        place.Description = model.Description?.Trim();
        place.Latitude = model.Latitude!.Value;
        place.Longitude = model.Longitude!.Value;
        place.CityId = cityId;
        place.CategoryId = categoryId;
        place.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();

        return PlaceEditResult.Success;
    }

    public async Task<PlaceDeleteResult> DeleteAsync(int id, ClaimsPrincipal user)
    {
        var place = await context.Places.FirstOrDefaultAsync(p => p.Id == id);

        if (place is null)
        {
            return PlaceDeleteResult.NotFound;
        }

        var access = await GetAccessAsync(user);

        if (!access.CanManage(place.CityId))
        {
            return PlaceDeleteResult.Forbidden;
        }

        // Nazwy plików pobieramy przed usunięciem, bo kaskada skasuje wpisy PlaceImages.
        var imageFileNames = await context.PlaceImages
            .Where(i => i.PlaceId == id)
            .Select(i => i.FileName)
            .ToListAsync();

        // Kaskada w AppDbContext usuwa też zdjęcia, zapisy użytkowników,
        // powiązania z trasami i promocje tego miejsca.
        context.Places.Remove(place);

        await context.SaveChangesAsync();

        // Pliki kasujemy dopiero po udanym zapisie w bazie.
        placeImageService.DeleteFiles(imageFileNames);

        return PlaceDeleteResult.Success;
    }

    // Role są w claimach (ciasteczko logowania), więc nie pytamy o nie bazy.
    // ManagedCityId czytamy z bazy, bo admin może go zmienić w każdej chwili.
    private async Task<PlaceAccess> GetAccessAsync(ClaimsPrincipal user)
    {
        if (user.IsInRole(Roles.Admin))
        {
            return new PlaceAccess(true, null);
        }

        if (!user.IsInRole(Roles.CityAdmin))
        {
            return new PlaceAccess(false, null);
        }

        var userId = userManager.GetUserId(user);

        var managedCityId = await context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.ManagedCityId)
            .FirstOrDefaultAsync();

        return new PlaceAccess(false, managedCityId);
    }
}
