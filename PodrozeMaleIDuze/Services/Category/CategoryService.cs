using Microsoft.EntityFrameworkCore;
using PodrozeMaleIDuze.Data;
using EntityCategory = PodrozeMaleIDuze.Models.Entities.Category;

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
}