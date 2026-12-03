using EntityCategory = PodrozeMaleIDuze.Models.Entities.Category;

namespace PodrozeMaleIDuze.Services.Category;

public interface ICategoryService
{
    public enum CategorySaveResult
        {
            Success,
            InvalidName,
            DuplicateName
        }

    Task<IReadOnlyList<EntityCategory>> GetAllAsync();
    Task<CategorySaveResult> CreateAsync(string? name);

}