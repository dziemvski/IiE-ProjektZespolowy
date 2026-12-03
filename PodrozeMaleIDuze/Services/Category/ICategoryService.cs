using EntityCategory = PodrozeMaleIDuze.Models.Entities.Category;

namespace PodrozeMaleIDuze.Services.Category;

public interface ICategoryService
{

    public enum CategorySaveResult
    {
        Success,
        InvalidName,
        DuplicateName,
        NotFound
    }


    Task<IReadOnlyList<EntityCategory>> GetAllAsync();
    Task<CategorySaveResult> CreateAsync(string? name);
    Task<CategorySaveResult> UpdateAsync(int id, string? name);

}