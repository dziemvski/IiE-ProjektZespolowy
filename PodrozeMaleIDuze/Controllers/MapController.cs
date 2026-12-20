using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PodrozeMaleIDuze.Constants;
using PodrozeMaleIDuze.Models.Entities;
using PodrozeMaleIDuze.Models.ViewModels.Map;
using PodrozeMaleIDuze.Services.City;

namespace PodrozeMaleIDuze.Controllers;

public class MapController(
    UserManager<ApplicationUser> userManager,
    ICityService cityService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var isAuthenticated = User.Identity?.IsAuthenticated == true;

        var role = User.IsInRole(Roles.Admin) ? Roles.Admin
            : User.IsInRole(Roles.CityAdmin) ? Roles.CityAdmin
            : isAuthenticated ? Roles.User
            : MapViewModel.GuestRole;

        var model = new MapViewModel
        {
            IsAuthenticated = isAuthenticated,
            UserName = User.Identity?.Name ?? string.Empty,
            Email = User.FindFirstValue(ClaimTypes.Email),
            Role = role
        };

        if (role == Roles.CityAdmin)
        {
            var user = await userManager.GetUserAsync(User);

            if (user?.ManagedCityId is int cityId)
            {
                var city = await cityService.GetByIdAsync(cityId);
                model.ManagedCityId = city?.Id;
                model.ManagedCity = city?.Name;
            }
        }

        return View(model);
    }
}