using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PodrozeMaleIDuze.Services.Category;

namespace PodrozeMaleIDuze.Controllers;

[ApiController]
[Route("api")]
[AllowAnonymous]
public class LookupController(ICategoryService categoryService) : ControllerBase
{
    // GET /api/categories
    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories()
    {
        var categories = await categoryService.GetOptionsAsync();
        return Ok(categories);
    }
}