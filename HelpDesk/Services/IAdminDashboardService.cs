using HelpDesk.ViewModels;

namespace HelpDesk.Services;

public interface IAdminDashboardService
{
    Task<AdminDashboardViewModel> GetDashboardAsync();
}