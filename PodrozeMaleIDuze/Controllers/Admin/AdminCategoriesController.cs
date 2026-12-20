using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PodrozeMaleIDuze.Constants;
using PodrozeMaleIDuze.Models.ViewModels.Categories;
using PodrozeMaleIDuze.Services.Category;
using static PodrozeMaleIDuze.Services.Category.ICategoryService;

namespace PodrozeMaleIDuze.Controllers.Admin;

[Authorize(Roles = Roles.Admin)]
public class AdminCategoriesController(ICategoryService categoryService) : Controller
{
    private const string DuplicateNameMessage = "Kategoria o takiej nazwie już istnieje.";

    // POST /AdminCategories/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel model)
    {
        if (!ModelState.IsValid)
            return BackToPanel(error: FirstModelError());

        var result = await categoryService.CreateAsync(model);

        return result == CategorySaveResult.Success
            ? BackToPanel(success: $"Dodano kategorię {model.Name.Trim()}.")
            : BackToPanel(error: DuplicateNameMessage);
    }

    // POST /AdminCategories/Update/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, CategoryFormViewModel model)
    {
        if (!ModelState.IsValid)
            return BackToPanel(error: FirstModelError());

        var result = await categoryService.UpdateAsync(id, model);

        return result switch
        {
            CategorySaveResult.Success => BackToPanel(success: "Zapisano zmiany kategorii."),
            CategorySaveResult.NotFound => NotFound(),
            _ => BackToPanel(error: DuplicateNameMessage)
        };
    }

    // POST /AdminCategories/Delete/{id}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await categoryService.DeleteAsync(id);

        return result switch
        {
            CategoryDeleteResult.Success => BackToPanel(success: "Usunięto kategorię."),
            CategoryDeleteResult.NotFound => NotFound(),
            _ => BackToPanel(error: "Nie można usunąć kategorii, która ma przypisane miejsca.")
        };
    }

    private IActionResult BackToPanel(string? success = null, string? error = null)
    {
        if (success is not null) TempData["Success"] = success;
        if (error is not null) TempData["CategoryError"] = error;

        return RedirectToAction("Index", "AdminPanel", null, "tabCategories");
    }

    private string FirstModelError()
    {
        return ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;
    }
}