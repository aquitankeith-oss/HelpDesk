namespace HelpDesk.ViewModels;

/// <summary>Short, friendly ages for dashboards: "5 min", "3 hours", "2 days".</summary>
public static class RelativeTime
{
    /// <summary>How long ago a UTC time was, without the word "ago" (for "Waiting 3 hours").</summary>
    public static string Age(DateTime utc)
    {
        var span = DateTime.UtcNow - utc;

        if (span.TotalMinutes < 1)
        {
            return "less than a minute";
        }

        if (span.TotalHours < 1)
        {
            return $"{(int)span.TotalMinutes} min";
        }

        if (span.TotalDays < 1)
        {
            var hours = (int)span.TotalHours;
            return hours == 1 ? "1 hour" : $"{hours} hours";
        }

        var days = (int)span.TotalDays;
        return days == 1 ? "1 day" : $"{days} days";
    }

    /// <summary>Same as <see cref="Age"/> with "ago" (for "Updated 3 hours ago").</summary>
    public static string Ago(DateTime utc) => $"{Age(utc)} ago";
}
