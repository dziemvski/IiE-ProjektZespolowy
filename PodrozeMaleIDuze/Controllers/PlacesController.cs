
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using PodrozeMaleIDuze.Constants;
using PodrozeMaleIDuze.Models.ViewModels.Places;
using PodrozeMaleIDuze.Services.Place;
using static PodrozeMaleIDuze.Services.Place.IPlaceService;

namespace PodrozeMaleIDuze.Controllers;

public class PlacesController(IPlaceService placeService) : Controller
{


    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Details([FromRoute] int id)
    {
        var place = await placeService.GetByIdAsync(id);

        if (place is null)
        {
            return NotFound();
        }

        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        ViewData["CanManage"] =
            userId is not null &&
            await placeService.CanManageCityAsync(
                userId, place.CityId);

        return View(place);
    }



    [HttpGet]
    [Authorize(Roles = Roles.Admin + "," + Roles.CityAdmin)]
    public async Task<IActionResult> Create()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (userId is null)
            return Challenge();

        var model = new PlaceFormViewModel();

        await placeService.PopulateFormOptionsAsync(model, userId);

        if (model.Cities.Count == 0)
            return Forbid();

        return View(model);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Admin + "," + Roles.CityAdmin)]
    public async Task<IActionResult> Create(PlaceFormViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (userId is null)
            return Challenge();

        if (ModelState.IsValid)
        {
            var result = await placeService.CreateAsync(model, userId);

            switch (result)
            {
                case PlaceCreateResult.Success:
                    TempData["Success"] = "Dodano nowe miejsce.";
                    return RedirectToAction(nameof(Create));

                case PlaceCreateResult.Forbidden:
                    return Forbid();

                case PlaceCreateResult.InvalidCity:
                    ModelState.AddModelError(
                        nameof(model.CityId),
                        "Wybrane miasto nie istnieje.");
                    break;

                case PlaceCreateResult.InvalidCategory:
                    ModelState.AddModelError(
                        nameof(model.CategoryId),
                        "Wybrana kategoria nie istnieje.");
                    break;

                case PlaceCreateResult.InvalidData:
                    ModelState.AddModelError(
                        string.Empty,
                        "Sprawdź poprawność danych.");
                    break;
            }
        }

        await placeService.PopulateFormOptionsAsync(model, userId);

        return View(model);
    }


    [HttpGet]
    [Authorize(Roles = Roles.Admin + "," + Roles.CityAdmin)]
    public async Task<IActionResult> Edit([FromRoute] int id)
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (userId is null)
        {
            return Challenge();
        }

        var place = await placeService.GetByIdAsync(id);

        if (place is null)
        {
            return NotFound();
        }

        if (!await placeService.CanManageCityAsync(
            userId, place.CityId))
        {
            return Forbid();
        }

        var model = new PlaceFormViewModel
        {
            Name = place.Name,
            Description = place.Desc,
            Latitude = place.Lat,
            Longitude = place.Lon,
            CityId = place.CityId,
            CategoryId = place.CategoryId
        };

        await placeService.PopulateFormOptionsAsync(
            model, userId);

        ViewData["PlaceId"] = id;

        return View(model);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Admin + "," + Roles.CityAdmin)]
    public async Task<IActionResult> Edit(
    [FromRoute] int id, PlaceFormViewModel model)
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (userId is null)
        {
            return Challenge();
        }

        var place = await placeService.GetByIdAsync(id);

        if (place is null)
        {
            return NotFound();
        }

        if (!await placeService.CanManageCityAsync(
            userId, place.CityId))
        {
            return Forbid();
        }

        if (ModelState.IsValid)
        {
            var result = await placeService.EditAsync(
                id, model, userId);

            switch (result)
            {
                case PlaceEditResult.Success:
                    TempData["Success"] =
                        "Zapisano zmiany miejsca.";

                    return RedirectToAction(
                        nameof(Details), new { id });

                case PlaceEditResult.NotFound:
                    return NotFound();

                case PlaceEditResult.Forbidden:
                    return Forbid();

                case PlaceEditResult.InvalidCity:
                    ModelState.AddModelError(
                        nameof(model.CityId),
                        "Wybrane miasto nie istnieje.");
                    break;

                case PlaceEditResult.InvalidCategory:
                    ModelState.AddModelError(
                        nameof(model.CategoryId),
                        "Wybrana kategoria nie istnieje.");
                    break;

                case PlaceEditResult.InvalidData:
                    ModelState.AddModelError(
                        string.Empty,
                        "Sprawdź poprawność danych.");
                    break;
            }
        }

        await placeService.PopulateFormOptionsAsync(
            model, userId);

        ViewData["PlaceId"] = id;

        return View(model);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roles.Admin + "," + Roles.CityAdmin)]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (userId is null)
        {
            return Challenge();
        }

        var result = await placeService.DeleteAsync(
            id, userId);

        switch (result)
        {
            case PlaceDeleteResult.Success:
                TempData["Success"] =
                    "Miejsce zostało usunięte.";

                return RedirectToAction(nameof(Create));

            case PlaceDeleteResult.NotFound:
                return NotFound();

            case PlaceDeleteResult.Forbidden:
                return Forbid();

            default:
                return BadRequest();
        }
    }

}
