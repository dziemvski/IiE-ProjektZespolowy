using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PodrozeMaleIDuze.Constants;
using PodrozeMaleIDuze.Data;
using PodrozeMaleIDuze.Models.Entities;
using PodrozeMaleIDuze.Models.ViewModels.Map;

namespace PodrozeMaleIDuze.Controllers;

public class MapController(AppDbContext db) : Controller
{
    public IActionResult Index()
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
            Role = role,
            ManagedCity = role == Roles.CityAdmin
                ? db.Users.Where(user => user.Id == User.FindFirstValue(ClaimTypes.NameIdentifier))
                    .Select(user => user.ManagedCity!.Name).FirstOrDefault()
                : null
        };

        return View(model);
    }
}
