using Microsoft.AspNetCore.Mvc;

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using PodrozeMaleIDuze.Constants;
using PodrozeMaleIDuze.Services.SavedPlace;

namespace PodrozeMaleIDuze.Controllers;

[Authorize(Roles = Roles.User)]
public class SavedController(ISavedPlaceService savedPlaceService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Challenge();

        var model = await savedPlaceService.GetForUserAsync(userId, cancellationToken);
        return View(model);
    }
}
