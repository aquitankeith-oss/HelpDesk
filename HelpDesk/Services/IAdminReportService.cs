using HelpDesk.ViewModels;

namespace HelpDesk.Services;

public interface IAdminReportService
{
    /// <summary>Both dates are inclusive and read as UTC days.</summary>
    Task<AdminReportViewModel> GetReportAsync(DateOnly from, DateOnly to);
}