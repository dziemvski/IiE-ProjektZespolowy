using Microsoft.EntityFrameworkCore;
using Npgsql;
using PodrozeMaleIDuze.Data;
using PodrozeMaleIDuze.Models.ViewModels.Categories;
using EntityCategory = PodrozeMaleIDuze.Models.Entities.Category;
using static PodrozeMaleIDuze.Services.Category.ICategoryService;

namespace PodrozeMaleIDuze.Services.Category;

public class CategoryService(AppDbContext context) : ICategoryService
{
    public async Task<IReadOnlyList<CategoryViewModel>> GetAllAsync()
    {
        return await context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryViewModel
            {
                Id = c.Id,
                Name = c.Name,
                PlacesCount = c.Places.Count
            }).ToListAsync();
    }

    public async Task<IReadOnlyList<CategoryOptionViewModel>> GetOptionsAsync()
    {
        return await context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryOptionViewModel
            {
                Id = c.Id,
                Name = c.Name
            }).ToListAsync();
    }

    public async Task<CategorySaveResult> CreateAsync(CategoryFormViewModel model)
    {
        var name = model.Name.Trim();

        if (await NameExistsAsync(name))
            return CategorySaveResult.DuplicateName;

        context.Categories.Add(new EntityCategory { Name = name });

        return await SaveAsync();
    }

    public async Task<CategorySaveResult> UpdateAsync(int id, CategoryFormViewModel model)
    {
        var category = await context.Categories.FindAsync(id);
        if (category is null)
            return CategorySaveResult.NotFound;

        var name = model.Name.Trim();

        if (await NameExistsAsync(name, excludeId: id))
            return CategorySaveResult.DuplicateName;

        category.Name = name;

        return await SaveAsync();
    }

    public async Task<CategoryDeleteResult> DeleteAsync(int id)
    {
        var category = await context.Categories.FindAsync(id);
        if (category is null)
            return CategoryDeleteResult.NotFound;

        if (await context.Places.AnyAsync(p => p.CategoryId == id))
            return CategoryDeleteResult.HasPlaces;

        context.Categories.Remove(category);

        try
        {
            await context.SaveChangesAsync();
            return CategoryDeleteResult.Success;
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            // ktoś dodał miejsce między sprawdzeniem a zapisem (FK jest Restrict)
            return CategoryDeleteResult.HasPlaces;
        }
    }

    private Task<bool> NameExistsAsync(string name, int? excludeId = null)
    {
        var lowered = name.ToLower();

        return context.Categories.AnyAsync(c =>
            c.Id != excludeId && c.Name.ToLower() == lowered);
    }

    private async Task<CategorySaveResult> SaveAsync()
    {
        try
        {
            await context.SaveChangesAsync();
            return CategorySaveResult.Success;
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return CategorySaveResult.DuplicateName;
        }
    }
}