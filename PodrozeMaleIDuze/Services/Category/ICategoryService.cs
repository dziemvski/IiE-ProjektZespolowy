using PodrozeMaleIDuze.Models.ViewModels.Categories;

namespace PodrozeMaleIDuze.Services.Category;

public interface ICategoryService
{
    public enum CategorySaveResult
    {
        Success,
        DuplicateName,
        NotFound
    }

    Task<IReadOnlyList<CategoryViewModel>> GetAllAsync();
    Task<CategorySaveResult> CreateAsync(CategoryFormViewModel model);
    Task<CategorySaveResult> UpdateAsync(int id, CategoryFormViewModel model);
}