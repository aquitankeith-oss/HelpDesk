namespace HelpDesk.Tests.E2E.Tests.Admin;

[TestFixture]
[Category("admin")]
public class AdminReportTests : BaseTest
{
    private static string ReportUrl(string query = "") => $"{TestConfig.BaseUrl}/AdminReports{query}";

    private static async Task<int> ReadAsync(IPage page, string selector) =>
        int.Parse((await page.Locator(selector).InnerTextAsync()).Trim());

    [Test]
    [Description("TC-ADM-70: the report page shows every section")]
    public async Task Reports_ShowAllSections()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await admin.GotoAsync(ReportUrl());

        var ids = new[]
        {
            "report-created", "report-resolved-count", "report-average", "report-category",
            "report-priority", "report-status", "report-resolved",
            "report-resolution-by-priority", "report-technicians"
        };

        foreach (var id in ids)
        {
            await Expect(admin.Locator($"#{id}")).ToBeVisibleAsync();
        }
    }

    [Test]
    [Description("TC-ADM-71: a new ticket raises the created count")]
    public async Task NewTicket_RaisesCreatedCount()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await admin.GotoAsync(ReportUrl());
        var created = await ReadAsync(admin, "#report-created");

        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await SubmitTicketAsync(Page, UniqueTitle("ReportNew"));

        await admin.ReloadAsync();
        Assert.That(await ReadAsync(admin, "#report-created"), Is.EqualTo(created + 1));
    }

    [Test]
    [Description("TC-ADM-72: a resolved ticket raises the resolved count")]
    public async Task ResolvedTicket_RaisesResolvedCount()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await admin.GotoAsync(ReportUrl());
        var resolved = await ReadAsync(admin, "#report-resolved-count");

        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("ReportResolve"));
        var tech = await ClaimTicketAsTechAsync(id);
        await ResolveTicketAsTechAsync(tech, "Replaced the faulty cable and tested the connection.");

        await admin.ReloadAsync();
        Assert.That(await ReadAsync(admin, "#report-resolved-count"), Is.EqualTo(resolved + 1));
    }

    [Test]
    [Description("TC-ADM-73: the average resolution time appears once there are at least 3 resolved tickets")]
    public async Task AverageResolutionTime_AppearsWithEnoughData()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);

        for (var i = 0; i < 3; i++)
        {
            var id = await SubmitTicketAsync(Page, UniqueTitle($"Average{i}"));
            var tech = await ClaimTicketAsTechAsync(id);
            await ResolveTicketAsTechAsync(tech, "Replaced the faulty cable and tested the connection.");
        }

        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await admin.GotoAsync(ReportUrl());
        await Expect(admin.Locator("#report-average")).Not.ToHaveTextAsync("Not enough data");
    }
    [Test]
    [Description("TC-ADM-74: a range with no tickets shows 'not enough data' and empty-chart messages")]
    public async Task EmptyRange_ShowsNoDataMessages()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await admin.GotoAsync(ReportUrl("?From=2099-01-01&To=2099-01-01"));

        await Expect(admin.Locator("#report-created")).ToHaveTextAsync("0");
        await Expect(admin.Locator("#report-average")).ToHaveTextAsync("Not enough data");
        await Expect(admin.Locator("#report-resolved")).ToContainTextAsync("No tickets were resolved in this range.");
        await Expect(admin.Locator("#report-category")).ToContainTextAsync("No tickets were created in this range.");
    }

    [Test]
    [Description("TC-ADM-75: swapped dates are put in order with a notice")]
    public async Task SwappedDates_ShowNotice()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await admin.GotoAsync(ReportUrl("?From=2026-03-10&To=2026-03-01"));
        await Expect(admin.Locator("#report-notice")).ToContainTextAsync("swapped");
    }

    [Test]
    [Description("TC-ADM-76: a range longer than 366 days is cut back with a notice")]
    public async Task TooLongRange_ShowsNotice()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await admin.GotoAsync(ReportUrl("?From=2000-01-01&To=2020-01-01"));
        await Expect(admin.Locator("#report-notice")).ToContainTextAsync("at most 366 days");
    }

    [Test]
    [Description("TC-ADM-77: technician workload is part of the report")]
    public async Task Report_ListsTechnicianWorkload()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await admin.GotoAsync(ReportUrl());
        await Expect(admin.Locator("#report-technicians")).ToContainTextAsync(TestConfig.TechnicianName);
    }
}