namespace HelpDesk.Tests.E2E.Tests.Admin;

[TestFixture]
[Category("admin")]
[Ignore("The admin dashboard was redesigned in jayrah-development and no longer has the stat-* / chart-* ids these tests use. Update the selectors, then remove this attribute.")]
public class AdminDashboardTests : BaseTest
{
    private static string DashboardUrl => $"{TestConfig.BaseUrl}/AdminDashboard";

    private static async Task<int> ReadAsync(IPage page, string selector) =>
        int.Parse((await page.Locator(selector).InnerTextAsync()).Trim());

    [Test]
    [Description("TC-ADM-12: the dashboard shows every summary card, the three charts and recent activity")]
    public async Task Dashboard_ShowsAllSections()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await admin.GotoAsync(DashboardUrl);

        var ids = new[]
        {
            "stat-total-users", "stat-total-technicians", "stat-total-tickets", "stat-open-tickets",
            "stat-inprogress-tickets", "stat-resolved-tickets", "stat-critical-tickets",
            "stat-high-tickets", "stat-unassigned-tickets", "stat-overdue-tickets",
            "chart-status", "chart-priority", "chart-category", "recent-activity"
        };

        foreach (var id in ids)
        {
            await Expect(admin.Locator($"#{id}")).ToBeVisibleAsync();
        }
    }

    [Test]
    [Description("TC-ADM-13: the navbar Dashboard link takes an administrator to the admin dashboard")]
    public async Task NavbarDashboardLink_OpensAdminDashboard()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await admin.GetByRole(AriaRole.Link, new() { Name = "Dashboard", Exact = true }).ClickAsync();
        await Expect(admin).ToHaveURLAsync(new Regex("AdminDashboard"));
    }

    [Test]
    [Description("TC-ADM-14: a new ticket raises the total and open counts")]
    public async Task NewTicket_RaisesTotalAndOpenCounts()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await admin.GotoAsync(DashboardUrl);
        var total = await ReadAsync(admin, "#stat-total-tickets");
        var open = await ReadAsync(admin, "#stat-open-tickets");

        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await SubmitTicketAsync(Page, UniqueTitle("DashNew"));

        await admin.ReloadAsync();
        Assert.That(await ReadAsync(admin, "#stat-total-tickets"), Is.EqualTo(total + 1));
        Assert.That(await ReadAsync(admin, "#stat-open-tickets"), Is.EqualTo(open + 1));
    }

    [Test]
    [Description("TC-ADM-15: a critical ticket raises the critical count")]
    public async Task CriticalTicket_RaisesCriticalCount()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await admin.GotoAsync(DashboardUrl);
        var critical = await ReadAsync(admin, "#stat-critical-tickets");

        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await SubmitTicketAsync(Page, UniqueTitle("DashCritical"), priority: "Critical");

        await admin.ReloadAsync();
        Assert.That(await ReadAsync(admin, "#stat-critical-tickets"), Is.EqualTo(critical + 1));
    }

    [Test]
    [Description("TC-ADM-16: a resolved ticket raises the resolved count")]
    public async Task ResolvedTicket_RaisesResolvedCount()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await admin.GotoAsync(DashboardUrl);
        var resolved = await ReadAsync(admin, "#stat-resolved-tickets");

        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("DashResolve"));
        var tech = await ClaimTicketAsTechAsync(id);
        await ResolveTicketAsTechAsync(tech, "Replaced the faulty cable and tested the connection.");

        await admin.ReloadAsync();
        Assert.That(await ReadAsync(admin, "#stat-resolved-tickets"), Is.EqualTo(resolved + 1));
    }

    [Test]
    [Description("TC-ADM-17: a deleted ticket is no longer counted")]
    public async Task DeletedTicket_IsNotCounted()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("DashDelete"));

        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await admin.GotoAsync(DashboardUrl);
        var total = await ReadAsync(admin, "#stat-total-tickets");

        var staff = new StaffTicketPage(admin);
        await staff.NavigateAsync(id);
        await staff.DeleteAsync();
        await Expect(staff.SuccessMessage).ToContainTextAsync("was deleted");

        await admin.GotoAsync(DashboardUrl);
        Assert.That(await ReadAsync(admin, "#stat-total-tickets"), Is.EqualTo(total - 1));
    }

    [Test]
    [Description("TC-ADM-18: the critical card opens the ticket list filtered to critical priority")]
    public async Task CriticalCard_OpensFilteredTicketList()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await admin.GotoAsync(DashboardUrl);
        await admin.GetByRole(AriaRole.Link, new() { Name = "View critical tickets" }).ClickAsync();
        await Expect(admin).ToHaveURLAsync(new Regex("Staff.*PriorityId=1"));
    }

    [Test]
    [Description("TC-ADM-19: an assignment appears in recent activity")]
    public async Task Assignment_AppearsInRecentActivity()
    {
        var title = UniqueTitle("DashActivity");
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, title);

        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var staff = new StaffTicketPage(admin);
        await staff.NavigateAsync(id);
        await staff.AssignAsync(TestConfig.TechnicianName);
        await Expect(staff.SuccessMessage).ToContainTextAsync("was assigned");

        await admin.GotoAsync(DashboardUrl);
        await Expect(admin.Locator("#recent-activity")).ToContainTextAsync(title);
    }
}