namespace HelpDesk.Models;

/// <summary>IDs of the seeded rows in TicketStatuses. Must match the seed data.</summary>
public static class TicketStatusIds
{
    public const int New = 1;
    public const int InProgress = 2;
    public const int WaitingForUser = 3;
    public const int Resolved = 4;
    public const int Closed = 5;
    public const int Cancelled = 6;
}

/// <summary>IDs of the seeded rows in TicketPriorities. Must match the seed data.</summary>
public static class PriorityIds
{
    public const int Critical = 1;
    public const int High = 2;
    public const int Medium = 3;
    public const int Low = 4;
}

/// <summary>Role names, for [Authorize(Roles = ...)] and seeding.</summary>
public static class RoleNames
{
    public const string Employee = "Employee";
    public const string Technician = "Technician";
    public const string Administrator = "Administrator";

    public static readonly string[] All = { Employee, Technician, Administrator };
}