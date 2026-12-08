using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PodrozeMaleIDuze.Constants;
using PodrozeMaleIDuze.Models.ViewModels.Trips;
using PodrozeMaleIDuze.Services.Trip;
using static PodrozeMaleIDuze.Services.Trip.ITripService;

namespace PodrozeMaleIDuze.Controllers;

[Authorize(Roles = Roles.User)]
public class TripsController(ITripService tripService) : Controller
{
    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // GET /Trips?tab=todo|done&selectedId=1
    [HttpGet]
    public async Task<IActionResult> Index(string tab = TripsViewModel.TodoTab, int? selectedId = null)
    {
        var model = await tripService.GetUserTripsAsync(CurrentUserId, tab, selectedId);
        return View(model);
    }

    // GET /Trips/Create
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new CreateTripViewModel
        {
            AvailablePlaces = await tripService.GetPlacesCatalogAsync(CurrentUserId)
        };
        return View(model);
    }

    // POST /Trips/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateTripViewModel model)
    {
        if (ModelState.IsValid)
        {
            var (result, tripId) = await tripService.CreateAsync(CurrentUserId, model);

            if (result == TripSaveResult.Success)
            {
                TempData["Success"] = $"Utworzono trasę {model.Name.Trim()}.";
                return RedirectToAction(nameof(Index), new { tab = TripsViewModel.TodoTab, selectedId = tripId });
            }

            ModelState.AddModelError(nameof(model.SelectedPlaceIds),
                $"Trasa musi mieć co najmniej {TripService.MinPlacesInTrip} istniejące miejsca.");
        }

        model.AvailablePlaces = await tripService.GetPlacesCatalogAsync(CurrentUserId);
        return View(model);
    }

    // POST /Trips/ToggleComplete
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleComplete(int id, string currentTab = TripsViewModel.TodoTab)
    {
        var result = await tripService.ToggleCompleteAsync(id, CurrentUserId);

        if (result == TripSaveResult.NotFound)
            return NotFound();

        return RedirectToAction(nameof(Index), new { tab = currentTab, selectedId = id });
    }
}