using EntityCategory = PodrozeMaleIDuze.Models.Entities.Category;

namespace PodrozeMaleIDuze.Services.Category;

public interface ICategoryService
{
    Task<IReadOnlyList<EntityCategory>> GetAllAsync();
}