using HelpDesk.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HelpDesk.Services;

public interface IUserAdminService
{
    Task<(IReadOnlyList<UserListItemViewModel> Items, int TotalCount)> GetUsersAsync(UserListFilter filter, int currentUserId);
    Task<EditUserViewModel?> GetForEditAsync(int userId);
    Task<string?> GetFullNameAsync(int userId);
    Task<List<SelectListItem>> GetDepartmentOptionsAsync(int? includeDepartmentId = null);

    Task<ServiceResult> CreateAsync(CreateUserViewModel model);
    Task<ServiceResult> UpdateAsync(int adminId, EditUserViewModel model);
    Task<ServiceResult> ResetPasswordAsync(int userId, string newPassword);

    Task<UserDetailsViewModel?> GetDetailsAsync(int userId, int ticketPage = 1);
}