using Microsoft.EntityFrameworkCore;
using PodrozeMaleIDuze.Data;
using EntityCategory = PodrozeMaleIDuze.Models.Entities.Category;
using Npgsql;
using static PodrozeMaleIDuze.Services.Category.ICategoryService;

namespace PodrozeMaleIDuze.Services.Category;

public class CategoryService(AppDbContext context) : ICategoryService
{
    public async Task<IReadOnlyList<EntityCategory>> GetAllAsync()
    {
        return await context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<CategorySaveResult> CreateAsync(string? name)
    {
        var cleanedName = name?.Trim();

        if (string.IsNullOrWhiteSpace(cleanedName) || cleanedName.Length > 50)
            return CategorySaveResult.InvalidName;

        var exists = await context.Categories
            .AnyAsync(c => c.Name.ToLower() == cleanedName.ToLower());

        if (exists)
            return CategorySaveResult.DuplicateName;

        context.Categories.Add(new EntityCategory { Name = cleanedName });

        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation
            })
        {
            return CategorySaveResult.DuplicateName;
        }

        return CategorySaveResult.Success;
    }


    public async Task<CategorySaveResult> UpdateAsync(int id, string? name)
    {
        var category = await context.Categories.FindAsync(id);

        if (category is null)
            return CategorySaveResult.NotFound;

        var cleanedName = name?.Trim();

        if (string.IsNullOrWhiteSpace(cleanedName) || cleanedName.Length > 50)
            return CategorySaveResult.InvalidName;

        var exists = await context.Categories
            .AnyAsync(c => c.Id != id &&
                           c.Name.ToLower() == cleanedName.ToLower());

        if (exists)
            return CategorySaveResult.DuplicateName;

        category.Name = cleanedName;

        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation
            })
        {
            return CategorySaveResult.DuplicateName;
        }

        return CategorySaveResult.Success;
    }


}