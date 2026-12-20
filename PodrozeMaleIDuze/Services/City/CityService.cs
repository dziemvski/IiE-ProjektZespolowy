using Microsoft.EntityFrameworkCore;
using PodrozeMaleIDuze.Data;
using PodrozeMaleIDuze.Models.ViewModels.Cities;

namespace PodrozeMaleIDuze.Services.City;

public class CityService(AppDbContext context) : ICityService
{
    public async Task<IReadOnlyList<CityOptionViewModel>> GetOptionsAsync()
    {
        return await context.Cities
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CityOptionViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Region = c.Region
            }).ToListAsync();
    }

    public async Task<CityOptionViewModel?> GetByIdAsync(int id)
    {
        return await context.Cities
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CityOptionViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Region = c.Region
            })
            .FirstOrDefaultAsync();
    }
}