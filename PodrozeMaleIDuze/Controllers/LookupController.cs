using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PodrozeMaleIDuze.Services.Category;
using PodrozeMaleIDuze.Services.City;

namespace PodrozeMaleIDuze.Controllers;

[ApiController]
[Route("api")]
[AllowAnonymous]
public class LookupController(ICategoryService categoryService, ICityService cityService) : ControllerBase
{
    // GET /api/categories
    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories()
    {
        var categories = await categoryService.GetOptionsAsync();
        return Ok(categories);
    }

    // GET /api/cities
    [HttpGet("cities")]
    public async Task<IActionResult> GetCities()
    {
        var cities = await cityService.GetOptionsAsync();
        return Ok(cities);
    }
}