using HelpDesk.ViewModels;

namespace HelpDesk.Services;

public interface ICategoryService
{
    Task<List<CategoryListItemViewModel>> GetAllAsync();
    Task<CategoryFormViewModel?> GetAsync(int id);
    Task<ServiceResult> CreateAsync(CategoryFormViewModel model);
    Task<ServiceResult> UpdateAsync(CategoryFormViewModel model);
    Task<ServiceResult> DeleteAsync(int id);
}