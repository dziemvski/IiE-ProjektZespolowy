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

    public enum CategoryDeleteResult
    {
        Success,
        NotFound,
        HasPlaces
    }

    Task<IReadOnlyList<CategoryViewModel>> GetAllAsync();
    Task<IReadOnlyList<CategoryOptionViewModel>> GetOptionsAsync();
    Task<CategorySaveResult> CreateAsync(CategoryFormViewModel model);
    Task<CategorySaveResult> UpdateAsync(int id, CategoryFormViewModel model);
    Task<CategoryDeleteResult> DeleteAsync(int id);
}