namespace HelpDesk.Tests.E2E.Utils;

public static class TestConfig
{
    // Set BASE_URL to override; otherwise use the https applicationUrl from launchSettings.json
    public static string BaseUrl =>
        Environment.GetEnvironmentVariable("BASE_URL") ?? "https://localhost:7297";

    public static int DefaultTimeout => 30_000;   // same as Playwright's default, so behavior is unchanged

    public const string DemoPassword = "Demo@12345";
    public const string NewUserPassword = "Reg@12345!";
    public const string TempPassword = "Temp@12345";

    public const string EmployeeEmail = "employee@helpdesk.com";
    public const string Employee2Email = "emp2@helpdesk.local";
    public const string TechnicianEmail = "technician@helpdesk.com";
    public const string AdminEmail = "admin@helpdesk.com";
    public const string TechnicianName = "John Doe";
}