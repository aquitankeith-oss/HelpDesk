using HelpDesk.ViewModels;

namespace HelpDesk.Services;

public interface IPriorityService
{
    Task<List<PriorityListItemViewModel>> GetAllAsync();
    Task<PriorityFormViewModel?> GetAsync(int id);
    Task<ServiceResult> UpdateAsync(PriorityFormViewModel model);
}