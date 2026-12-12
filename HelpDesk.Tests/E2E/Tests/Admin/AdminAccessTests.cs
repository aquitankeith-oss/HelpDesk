namespace HelpDesk.Tests.E2E.Tests.Admin;

[TestFixture]
[Category("admin")]
public class AdminAccessTests : BaseTest
{
    private static readonly string[] AdminPaths =
    {
        "/AdminDashboard",
        "/AdminTechnicians",
        "/AdminTechnicians/Create",
        "/AdminPriorities",
        "/AdminReports",
        "/AdminUsers/Details/1"
    };

    [TestCaseSource(nameof(AdminPaths))]
    [Description("TC-ADM-11: technicians cannot open the new administration pages")]
    public async Task Technician_IsDenied(string path)
    {
        var tech = await OpenLoggedInPageAsync(TestConfig.TechnicianEmail);
        await tech.GotoAsync($"{TestConfig.BaseUrl}{path}");
        await Expect(tech).ToHaveURLAsync(new Regex("AccessDenied"));
    }

    [TestCaseSource(nameof(AdminPaths))]
    [Description("TC-ADM-11b: employees cannot open the new administration pages")]
    public async Task Employee_IsDenied(string path)
    {
        var employee = await OpenLoggedInPageAsync(TestConfig.EmployeeEmail);
        await employee.GotoAsync($"{TestConfig.BaseUrl}{path}");
        await Expect(employee).ToHaveURLAsync(new Regex("AccessDenied"));
    }

    [TestCaseSource(nameof(AdminPaths))]
    [Description("TC-ADM-11c: visitors who are not logged in are sent to the login page")]
    public async Task Anonymous_IsSentToLogin(string path)
    {
        var visitor = await NewWindowAsync();
        await visitor.GotoAsync($"{TestConfig.BaseUrl}{path}");
        await Expect(visitor).ToHaveURLAsync(new Regex("Account/Login"));
    }
}