using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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

    [HttpGet("/api/saved/ids")]
    public async Task<IActionResult> GetIds(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        return Ok(await savedPlaceService.GetSavedPlaceIdsAsync(userId, cancellationToken));
    }

    [HttpPost("/api/saved/{placeId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(int placeId, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        return await savedPlaceService.SaveAsync(userId, placeId, cancellationToken)
            ? NoContent()
            : NotFound(new { error = "Nie znaleziono miejsca." });
    }

    [HttpDelete("/api/saved/{placeId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int placeId, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        return await savedPlaceService.RemoveAsync(userId, placeId, cancellationToken)
            ? NoContent()
            : NotFound(new { error = "To miejsce nie jest zapisane." });
    }

    [HttpPost("/api/saved/{placeId:int}/visited")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetVisited(int placeId, [FromForm] bool isVisited,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        return await savedPlaceService.SetVisitedAsync(userId, placeId, isVisited, cancellationToken)
            ? NoContent()
            : NotFound(new { error = "To miejsce nie jest zapisane." });
    }
}