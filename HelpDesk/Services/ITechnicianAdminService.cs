using HelpDesk.ViewModels;

namespace HelpDesk.Services;

public interface ITechnicianAdminService
{
    /// <summary>
    /// Every user who still has the Technician role, with open and overdue tickets right now,
    /// plus resolutions recorded between the two dates (end date exclusive).
    /// </summary>
    Task<List<TechnicianWorkloadViewModel>> GetWorkloadAsync(DateTime periodStartUtc, DateTime periodEndUtc);

    Task<TechnicianDetailsViewModel?> GetDetailsAsync(int technicianId);
}