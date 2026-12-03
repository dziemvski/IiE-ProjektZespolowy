using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PodrozeMaleIDuze.Constants;
using PodrozeMaleIDuze.Services.Category;

namespace PodrozeMaleIDuze.Controllers;

[Authorize(Roles = Roles.Admin)]
[Route("Categories")]
public class CategoriesController(ICategoryService categoryService) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        return View(await categoryService.GetAllAsync());
    }
}