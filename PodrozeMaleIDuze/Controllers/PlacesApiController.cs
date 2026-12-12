
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PodrozeMaleIDuze.Services.Place;

namespace PodrozeMaleIDuze.Controllers;

[ApiController]
[Route("api/places")]
[AllowAnonymous]
public class PlacesApiController(IPlaceService placeService)
    : ControllerBase
{
    // GET /api/places
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] int? categoryId,
        [FromQuery] int? cityId,
        [FromQuery] string? q)
    {
        var places = await placeService.GetAllAsync(
            categoryId, cityId, q);

        return Ok(places);
    }

    // GET /api/places/{id}
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var place = await placeService.GetByIdAsync(id);

        if (place is null)
        {
            return NotFound();
        }

        return Ok(place);
    }
}
