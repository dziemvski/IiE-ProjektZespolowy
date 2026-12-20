using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PodrozeMaleIDuze.Constants;
using PodrozeMaleIDuze.Models.ViewModels.Places;
using PodrozeMaleIDuze.Services.Place;
using static PodrozeMaleIDuze.Services.Place.IPlaceService;

namespace PodrozeMaleIDuze.Controllers;

[ApiController]
[Route("api/places")]
public class PlacesApiController(IPlaceService placeService) : ControllerBase
{
    private const string ManagerRoles = Roles.Admin + "," + Roles.CityAdmin;

    // GET /api/places?categoryId=&cityId=&q=
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetAll(
        [FromQuery] int? categoryId,
        [FromQuery] int? cityId,
        [FromQuery] string? q)
    {
        var places = await placeService.GetAllAsync(categoryId, cityId, q);

        return Ok(places);
    }

    // GET /api/places/{id} – szczegóły do dolnego panelu mapy
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(int id)
    {
        var place = await placeService.GetByIdAsync(id);

        return place is null ? Error(404, "Nie znaleziono miejsca.") : Ok(place);
    }

    // POST /api/places
    [HttpPost]
    [Authorize(Roles = ManagerRoles)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromBody] PlaceFormViewModel model)
    {
        var (result, placeId) = await placeService.CreateAsync(model, User);

        if (result != PlaceCreateResult.Success)
        {
            return result switch
            {
                PlaceCreateResult.Forbidden => Error(403, "Nie możesz dodawać miejsc w tym mieście."),
                PlaceCreateResult.InvalidCity => Error(400, "Wybrane miasto nie istnieje."),
                _ => Error(400, "Wybrana kategoria nie istnieje.")
            };
        }

        var place = await placeService.GetByIdAsync(placeId!.Value);

        return CreatedAtAction(nameof(GetById), new { id = placeId }, place);
    }

    // PUT /api/places/{id}
    [HttpPut("{id:int}")]
    [Authorize(Roles = ManagerRoles)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [FromBody] PlaceFormViewModel model)
    {
        var result = await placeService.EditAsync(id, model, User);

        if (result != PlaceEditResult.Success)
        {
            return result switch
            {
                PlaceEditResult.NotFound => Error(404, "Nie znaleziono miejsca."),
                PlaceEditResult.Forbidden => Error(403, "Nie możesz edytować miejsc w tym mieście."),
                PlaceEditResult.InvalidCity => Error(400, "Wybrane miasto nie istnieje."),
                _ => Error(400, "Wybrana kategoria nie istnieje.")
            };
        }

        var place = await placeService.GetByIdAsync(id);

        return Ok(place);
    }

    // DELETE /api/places/{id}
    [HttpDelete("{id:int}")]
    [Authorize(Roles = ManagerRoles)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await placeService.DeleteAsync(id, User);

        return result switch
        {
            PlaceDeleteResult.Success => NoContent(),
            PlaceDeleteResult.NotFound => Error(404, "Nie znaleziono miejsca."),
            _ => Error(403, "Nie możesz usuwać miejsc w tym mieście.")
        };
    }

    private ObjectResult Error(int status, string message) =>
        StatusCode(status, new { error = message });
}