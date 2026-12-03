using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PodrozeMaleIDuze.Constants;
using PodrozeMaleIDuze.Services.Category;
using static PodrozeMaleIDuze.Services.Category.ICategoryService;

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

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromForm] string? name)
    {
        var result = await categoryService.CreateAsync(name);

        if (result == CategorySaveResult.Success)
            return RedirectToAction(nameof(Index));

        var message = result == CategorySaveResult.DuplicateName
            ? "Kategoria o takiej nazwie już istnieje."
            : "Nazwa musi mieć od 1 do 50 znaków.";

        ModelState.AddModelError(string.Empty, message);

        return View(nameof(Index), await categoryService.GetAllAsync());
    }


    [HttpPost("Update/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, [FromForm] string? name)
    {
        var result = await categoryService.UpdateAsync(id, name);

        if (result == CategorySaveResult.NotFound)
            return NotFound();

        if (result == CategorySaveResult.Success)
            return RedirectToAction(nameof(Index));

        var message = result == CategorySaveResult.DuplicateName
            ? "Kategoria o takiej nazwie już istnieje."
            : "Nazwa musi mieć od 1 do 50 znaków.";

        ModelState.AddModelError(string.Empty, message);

        return View(nameof(Index), await categoryService.GetAllAsync());
    }


}