using PodrozeMaleIDuze.Models.ViewModels.Cities;

namespace PodrozeMaleIDuze.Services.City;

public interface ICityService
{
    Task<IReadOnlyList<CityOptionViewModel>> GetOptionsAsync();
}