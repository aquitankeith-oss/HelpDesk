using HelpDesk.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HelpDesk.Services;

public interface IStaffTicketService
{
    Task<(IReadOnlyList<StaffTicketListItemViewModel> Items, int TotalCount)> GetTicketsAsync(
        int userId, bool isAdmin, StaffTicketFilter filter);
    Task<(int Queue, int Mine)> GetCountsAsync(int userId);
    Task<StaffTicketDetailsViewModel?> GetDetailsAsync(int userId, bool isAdmin, int ticketId);
    Task<List<SelectListItem>> GetTechnicianOptionsAsync();

    Task<ServiceResult> ClaimAsync(int userId, int ticketId);
    Task<ServiceResult> AssignAsync(int adminId, int ticketId, int technicianId, string? note);
    Task<ServiceResult> SetStatusAsync(int userId, bool isAdmin, int ticketId, int newStatusId);
    Task<ServiceResult> AddMessageAsync(int userId, bool isAdmin, int ticketId, string message, bool isInternal);
    Task<ServiceResult> ResolveAsync(int userId, bool isAdmin, int ticketId, string notes);
    Task<ServiceResult> UpdateClassificationAsync(int userId, bool isAdmin, int ticketId, int categoryId, int priorityId);
    Task<ServiceResult> CloseAsync(int adminId, int ticketId);
    Task<ServiceResult> DeleteTicketAsync(int adminId, int ticketId);
    Task<ServiceResult> RestoreTicketAsync(int adminId, int ticketId);
    Task<IReadOnlyList<DeletedTicketItemViewModel>> GetDeletedTicketsAsync();

}