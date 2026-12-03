namespace HelpDesk.ViewModels;

public class ReportFilter
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
}

public class ResolutionByPriorityViewModel
{
    public string PriorityName { get; set; } = string.Empty;
    public byte Level { get; set; }
    public int TargetHours { get; set; }
    public int ResolvedCount { get; set; }

    /// <summary>Null when there are too few resolved tickets to average.</summary>
    public double? AverageHours { get; set; }

    public bool MeetsTarget => AverageHours.HasValue && AverageHours.Value <= TargetHours;
}

public class AdminReportViewModel
{
    /// <summary>Fewest resolved tickets needed before an average is shown.</summary>
    public const int MinSampleForAverage = 3;

    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public string? Notice { get; set; }

    public int TicketsCreated { get; set; }
    public int TicketsResolved { get; set; }

    /// <summary>Null when there are too few resolved tickets to average.</summary>
    public double? AverageResolutionHours { get; set; }

    public string ResolvedBucketLabel { get; set; } = "per day";

    public IReadOnlyList<BarRowViewModel> ByCategory { get; set; } = Array.Empty<BarRowViewModel>();
    public IReadOnlyList<BarRowViewModel> ByPriority { get; set; } = Array.Empty<BarRowViewModel>();
    public IReadOnlyList<BarRowViewModel> ByStatus { get; set; } = Array.Empty<BarRowViewModel>();
    public IReadOnlyList<BarRowViewModel> ResolvedOverTime { get; set; } = Array.Empty<BarRowViewModel>();
    public IReadOnlyList<ResolutionByPriorityViewModel> ResolutionByPriority { get; set; } = Array.Empty<ResolutionByPriorityViewModel>();
    public IReadOnlyList<TechnicianWorkloadViewModel> Technicians { get; set; } = Array.Empty<TechnicianWorkloadViewModel>();
}