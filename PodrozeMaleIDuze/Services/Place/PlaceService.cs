
using Microsoft.EntityFrameworkCore;
using PodrozeMaleIDuze.Data;
using PodrozeMaleIDuze.Models.ViewModels.Places;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using PodrozeMaleIDuze.Constants;
using PodrozeMaleIDuze.Models.Entities;
using EntityPlace = PodrozeMaleIDuze.Models.Entities.Place;
using static PodrozeMaleIDuze.Services.Place.IPlaceService;


namespace PodrozeMaleIDuze.Services.Place;


public class PlaceService(
    AppDbContext context,
    UserManager<ApplicationUser> userManager) : IPlaceService

{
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
            var text = q.Trim().ToLower();

            query = query.Where(p =>
                p.Name.ToLower().Contains(text) ||
                (p.Description != null &&
                 p.Description.ToLower().Contains(text)) ||
                p.City.Name.ToLower().Contains(text) ||
                p.Category.Name.ToLower().Contains(text));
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
                    .Select(i => i.FileName)
                    .ToList()
            })
            .FirstOrDefaultAsync();
    }

    public async Task<bool> CanManageCityAsync(
        string userId, int cityId)
    {
        var user = await userManager.FindByIdAsync(userId);

        if (user is null)
            return false;

        if (await userManager.IsInRoleAsync(user, Roles.Admin))
            return true;

        if (await userManager.IsInRoleAsync(user, Roles.CityAdmin))
            return user.ManagedCityId == cityId;

        return false;
    }


    public async Task PopulateFormOptionsAsync(
        PlaceFormViewModel model, string userId)
    {
        var user = await userManager.FindByIdAsync(userId);

        var cities = context.Cities.AsNoTracking();

        if (user is null)
        {
            cities = cities.Where(c => false);
        }
        else if (!await userManager.IsInRoleAsync(user, Roles.Admin))
        {
            if (await userManager.IsInRoleAsync(user, Roles.CityAdmin))
            {
                cities = cities.Where(c => c.Id == user.ManagedCityId);
            }
            else
            {
                cities = cities.Where(c => false);
            }
        }

        model.Cities = await cities
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.Name
            })
            .ToListAsync();

        model.Categories = await context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.Name
            })
            .ToListAsync();
    }


    public async Task<PlaceCreateResult> CreateAsync(
        PlaceFormViewModel model, string userId)
    {
        if (!await CanManageCityAsync(userId, model.CityId))
            return PlaceCreateResult.Forbidden;

        if (!IsValidPlaceData(model))
        {
            return PlaceCreateResult.InvalidData;
        }

        if (!await context.Cities.AnyAsync(
            c => c.Id == model.CityId))
        {
            return PlaceCreateResult.InvalidCity;
        }

        if (!await context.Categories.AnyAsync(
            c => c.Id == model.CategoryId))
        {
            return PlaceCreateResult.InvalidCategory;
        }

        var place = new EntityPlace
        {
            Name = model.Name.Trim(),
            Description = model.Description?.Trim(),
            Latitude = model.Latitude!.Value,
            Longitude = model.Longitude!.Value,
            CityId = model.CityId,
            CategoryId = model.CategoryId,
            CreatedByUserId = userId,
            CreatedAt = DateTime.UtcNow
        };

        context.Places.Add(place);

        await context.SaveChangesAsync();

        return PlaceCreateResult.Success;
    }


    private static bool IsValidPlaceData(PlaceFormViewModel model)
    {
        return !string.IsNullOrWhiteSpace(model.Name)
            && model.Name.Length <= 100
            && (model.Description?.Length ?? 0) <= 1000
            && model.Latitude.HasValue
            && model.Longitude.HasValue
            && double.IsFinite(model.Latitude.Value)
            && double.IsFinite(model.Longitude.Value)
            && model.Latitude.Value >= -90
            && model.Latitude.Value <= 90
            && model.Longitude.Value >= -180
            && model.Longitude.Value <= 180;
    }


    public async Task<PlaceEditResult> EditAsync(
        int id, PlaceFormViewModel model, string userId)
    {
        var place = await context.Places
            .FirstOrDefaultAsync(p => p.Id == id);

        if (place is null)
        {
            return PlaceEditResult.NotFound;
        }

        // Uprawnienia do obecnego miasta miejsca.
        if (!await CanManageCityAsync(userId, place.CityId))
        {
            return PlaceEditResult.Forbidden;
        }

        // Uprawnienia do miasta wybranego w formularzu.
        if (!await CanManageCityAsync(userId, model.CityId))
        {
            return PlaceEditResult.Forbidden;
        }

        if (!IsValidPlaceData(model))
        {
            return PlaceEditResult.InvalidData;
        }

        if (!await context.Cities
            .AnyAsync(c => c.Id == model.CityId))
        {
            return PlaceEditResult.InvalidCity;
        }

        if (!await context.Categories
            .AnyAsync(c => c.Id == model.CategoryId))
        {
            return PlaceEditResult.InvalidCategory;
        }

        place.Name = model.Name.Trim();
        place.Description = model.Description?.Trim();
        place.Latitude = model.Latitude!.Value;
        place.Longitude = model.Longitude!.Value;
        place.CityId = model.CityId;
        place.CategoryId = model.CategoryId;
        place.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync();

        return PlaceEditResult.Success;
    }


    public async Task<PlaceDeleteResult> DeleteAsync(
        int id, string userId)
    {
        var place = await context.Places
            .FirstOrDefaultAsync(p => p.Id == id);

        if (place is null)
        {
            return PlaceDeleteResult.NotFound;
        }

        if (!await CanManageCityAsync(userId, place.CityId))
        {
            return PlaceDeleteResult.Forbidden;
        }

        context.Places.Remove(place);

        await context.SaveChangesAsync();

        return PlaceDeleteResult.Success;
    }

}
