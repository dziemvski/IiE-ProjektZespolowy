using Microsoft.EntityFrameworkCore;
using PodrozeMaleIDuze.Data;
using PodrozeMaleIDuze.Models.ViewModels.Cities;

namespace PodrozeMaleIDuze.Services.City;

public class CityService(AppDbContext context) : ICityService
{
    public async Task<IReadOnlyList<CityViewModel>> GetAllAsync()
    {
        return await context.Cities
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CityViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Region = c.Region
            }).ToListAsync();
    }
}