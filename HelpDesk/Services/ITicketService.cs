using HelpDesk.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HelpDesk.Services;

public interface ITicketService
{
    Task<(IReadOnlyList<TicketListItemViewModel> Items, int TotalCount)> GetMyTicketsAsync(int userId, TicketListFilter filter);

    Task<EmployeeDashboardViewModel> GetDashboardAsync(int userId);
    Task<TicketDetailsViewModel?> GetMyTicketDetailsAsync(int userId, int ticketId);

    Task<ServiceResult> CreateTicketAsync(int userId, CreateTicketViewModel model);
    Task<ServiceResult> UpdateTicketAsync(int userId, EditTicketViewModel model);
    Task<ServiceResult> CancelTicketAsync(int userId, int ticketId);
    Task<ServiceResult> AddCommentAsync(int userId, int ticketId, string message, int? informationRequestId = null);
    Task<ServiceResult> ConfirmResolutionAsync(int userId, int ticketId);
    Task<ServiceResult> ReopenAsync(int userId, int ticketId, string? reason);
    Task<List<SelectListItem>> GetCategoryOptionsAsync();
    Task<List<SelectListItem>> GetPriorityOptionsAsync();
    Task<List<SelectListItem>> GetStatusOptionsAsync();
}