namespace HelpDesk.Tests.E2E.Utils;

public static class TestConfig
{
    // Matches the HTTP launch profile and the dedicated E2E launch profile.
    // Set BASE_URL when the application is hosted at a different address.
    public static string BaseUrl =>
        Environment.GetEnvironmentVariable("BASE_URL") ?? "http://localhost:5122";

    public static int DefaultTimeout => 30_000;

    public const string DemoPassword = "Demo@12345";
    public const string NewUserPassword = "Reg@12345!";
    public const string TempPassword = "Temp@12345";

    public const string EmployeeEmail = "employee@helpdesk.com";
    public const string Employee2Email = "emp2@helpdesk.local";
    public const string TechnicianEmail = "technician@helpdesk.com";
    public const string AdminEmail = "admin@helpdesk.com";
    public const string TechnicianName = "John Doe";
}