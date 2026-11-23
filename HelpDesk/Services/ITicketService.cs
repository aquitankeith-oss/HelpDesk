using HelpDesk.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HelpDesk.Services;

public interface ITicketService
{
    Task<(IReadOnlyList<TicketListItemViewModel> Items, int TotalCount)> GetMyTicketsAsync(int userId, TicketListFilter filter);
    Task<TicketDetailsViewModel?> GetMyTicketDetailsAsync(int userId, int ticketId);

    Task<ServiceResult> CreateTicketAsync(int userId, CreateTicketViewModel model);
    Task<ServiceResult> UpdateTicketAsync(int userId, EditTicketViewModel model);
    Task<ServiceResult> CancelTicketAsync(int userId, int ticketId);
    Task<ServiceResult> AddCommentAsync(int userId, int ticketId, string message);

    Task<List<SelectListItem>> GetCategoryOptionsAsync();
    Task<List<SelectListItem>> GetPriorityOptionsAsync();
    Task<List<SelectListItem>> GetStatusOptionsAsync();
}