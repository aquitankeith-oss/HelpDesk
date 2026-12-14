using HelpDesk.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HelpDesk.Services;

public interface IStaffTicketService
{
    Task<(IReadOnlyList<StaffTicketListItemViewModel> Items, int TotalCount)> GetTicketsAsync(
        int userId, bool isAdmin, StaffTicketFilter filter);
    Task<(int Queue, int Mine)> GetCountsAsync(int userId);
    Task<TechnicianDashboardViewModel> GetTechnicianDashboardAsync(int userId);
    Task<StaffTicketDetailsViewModel?> GetDetailsAsync(int userId, bool isAdmin, int ticketId);
    Task<List<SelectListItem>> GetTechnicianOptionsAsync(int? selectedTechnicianId = null);

    Task<ServiceResult> ClaimAsync(int userId, int ticketId);
    Task<ServiceResult> AssignAsync(int adminId, int ticketId, int technicianId, string? note);
    Task<ServiceResult> SetStatusAsync(int userId, bool isAdmin, int ticketId, int newStatusId, string? explanation);
    Task<ServiceResult> AddMessageAsync(int userId, bool isAdmin, int ticketId, string message, StaffMessageKind kind);
    Task<ServiceResult> ResolveAsync(int userId, bool isAdmin, int ticketId, ResolveViewModel model);
    Task<ServiceResult> UpdateClassificationAsync(int userId, bool isAdmin, int ticketId, int categoryId, int priorityId);
    Task<ServiceResult> CloseAsync(int adminId, int ticketId);

    Task<ServiceResult> DeleteTicketAsync(int adminId, int ticketId);
    Task<ServiceResult> RestoreTicketAsync(int adminId, int ticketId);
    Task<IReadOnlyList<DeletedTicketItemViewModel>> GetDeletedTicketsAsync();
    Task<DeletedTicketDetailsViewModel?> GetDeletedTicketAsync(int ticketId);
}