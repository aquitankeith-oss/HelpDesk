using System.Text.RegularExpressions;
using Microsoft.Playwright;
using NUnit.Framework;

namespace HelpDesk.Tests.E2E;

[TestFixture]
public class TechnicianModuleTests : E2ETestBase
{
    private const string TempPassword = "Temp@12345";

    private static async Task<int> StatAsync(IPage page, string id) =>
        int.Parse((await page.Locator($"#{id}").InnerTextAsync()).Trim());

    // Creates a second technician through the real admin form.
    private async Task<string> CreateSecondTechnicianAsync()
    {
        var email = $"tech2.{Guid.NewGuid().ToString("N")[..8]}@helpdesk.local";
        var admin = await OpenLoggedInPageAsync("admin@helpdesk.local");

        await admin.GotoAsync($"{BaseUrl}/AdminUsers/Create");
        await admin.GetByLabel("Full Name").FillAsync("Second Technician");
        await admin.GetByLabel("Email Address").FillAsync(email);
        await admin.GetByLabel("Department", new() { Exact = true })
            .SelectOptionAsync(new SelectOptionValue { Label = "IT Support" });
        await admin.GetByLabel("Temporary Password").FillAsync(TempPassword);
        await admin.GetByLabel("Confirm Password").FillAsync(TempPassword);
        await admin.GetByLabel("Employee", new() { Exact = true }).UncheckAsync();
        await admin.GetByLabel("Technician", new() { Exact = true }).CheckAsync();
        await admin.GetByRole(AriaRole.Button, new() { Name = "Create user" }).ClickAsync();
        await Expect(admin.Locator("#status-success")).ToContainTextAsync("was created");

        return email;
    }

    // TC-TECH-01: technicians land on their own dashboard
    [Test]
    public async Task Technician_LandsOnDashboardAfterLogin()
    {
        await LoginAndWaitAsync("tech1@helpdesk.local");

        await Expect(Page).ToHaveURLAsync(new Regex("/Staff/Dashboard"));
        await Expect(Page.Locator("#dashboard-title")).ToHaveTextAsync("Technician dashboard");
    }

    // TC-TECH-02: dashboard counts follow a ticket from the queue to resolution
    [Test]
    public async Task Dashboard_CountsFollowTheWorkflow()
    {
        var tech = await OpenLoggedInPageAsync("tech1@helpdesk.local");
        await tech.GotoAsync($"{BaseUrl}/Staff/Dashboard");
        var queue0 = await StatAsync(tech, "stat-queue");
        var mine0 = await StatAsync(tech, "stat-mine");
        var progress0 = await StatAsync(tech, "stat-inprogress");
        var resolved0 = await StatAsync(tech, "stat-resolved");

        await LoginAndWaitAsync("emp1@helpdesk.local");
        var id = await SubmitTicketAsync(Page, UniqueTitle("DashFlow"));

        await tech.ReloadAsync();
        Assert.That(await StatAsync(tech, "stat-queue"), Is.EqualTo(queue0 + 1));

        await tech.GotoAsync($"{BaseUrl}/Staff/Details/{id}");
        await tech.GetByRole(AriaRole.Button, new() { Name = "Claim this ticket" }).ClickAsync();
        await Expect(tech.Locator("#ticket-status")).ToHaveTextAsync("In Progress");

        await tech.GotoAsync($"{BaseUrl}/Staff/Dashboard");
        Assert.That(await StatAsync(tech, "stat-queue"), Is.EqualTo(queue0));
        Assert.That(await StatAsync(tech, "stat-mine"), Is.EqualTo(mine0 + 1));
        Assert.That(await StatAsync(tech, "stat-inprogress"), Is.EqualTo(progress0 + 1));

        await tech.GotoAsync($"{BaseUrl}/Staff/Details/{id}");
        await ResolveTicketAsTechAsync(tech, "Restarted the service and confirmed it works.");

        await tech.GotoAsync($"{BaseUrl}/Staff/Dashboard");
        Assert.That(await StatAsync(tech, "stat-inprogress"), Is.EqualTo(progress0));
        Assert.That(await StatAsync(tech, "stat-resolved"), Is.EqualTo(resolved0 + 1));
    }

    // TC-TECH-03: the resolution record has steps, root cause, and description,
    // and the requester sees the description and root cause but not the steps
    [Test]
    public async Task ResolutionRecord_IsStructured_AndStepsStayInternal()
    {
        var token = Guid.NewGuid().ToString("N")[..6];
        var steps = $"Ran diagnostics {token} and inspected the cabling.";
        var rootCause = $"Failed patch cable {token}";
        var description = $"Replaced the cable {token} and tested the link.";

        await RegisterNewEmployeeAsync(Page);
        var id = await SubmitTicketAsync(Page, UniqueTitle("Record"));

        var tech = await ClaimTicketAsTechAsync(id);
        await ResolveTicketAsTechAsync(tech, description, rootCause, steps);

        await Expect(tech.Locator("#resolution-record")).ToContainTextAsync(description);
        await Expect(tech.Locator("#resolution-record")).ToContainTextAsync(steps);
        await Expect(tech.Locator("#resolution-record")).ToContainTextAsync(rootCause);
        await Expect(tech.Locator("#resolution-record")).ToContainTextAsync("Juan dela Cruz");

        await Page.GotoAsync($"{BaseUrl}/Tickets/Details/{id}");
        await Expect(Page.Locator("#resolution-panel")).ToContainTextAsync(description);
        await Expect(Page.Locator("#resolution-panel")).ToContainTextAsync(rootCause);
        await Expect(Page.Locator("body")).Not.ToContainTextAsync(steps);
    }

    // TC-TECH-04: the resolution form validates required fields
    [Test]
    public async Task Resolve_WithEmptyForm_ShowsValidationMessages()
    {
        await LoginAndWaitAsync("emp1@helpdesk.local");
        var id = await SubmitTicketAsync(Page, UniqueTitle("Empty"));
        var tech = await ClaimTicketAsTechAsync(id);

        await tech.GetByRole(AriaRole.Button, new() { Name = "Resolve ticket" }).ClickAsync();

        await Expect(tech.GetByText("Please record the troubleshooting steps you took.")).ToBeVisibleAsync();
        await Expect(tech.GetByText("Please describe how the problem was resolved.")).ToBeVisibleAsync();
        await Expect(tech.Locator("#ticket-status")).ToHaveTextAsync("In Progress");
    }

    // TC-TECH-05: a status change carries an optional explanation that the requester can read
    [Test]
    public async Task WaitingForUser_ExplanationIsVisibleToRequester()
    {
        await LoginAndWaitAsync("emp1@helpdesk.local");
        var id = await SubmitTicketAsync(Page, UniqueTitle("Explain"));
        var tech = await ClaimTicketAsTechAsync(id);

        var explanation = $"Please send the device model {Guid.NewGuid().ToString("N")[..6]}.";
        await tech.GetByLabel("What do you need from the requester? (optional)").FillAsync(explanation);
        await tech.GetByRole(AriaRole.Button, new() { Name = "Mark as Waiting for User" }).ClickAsync();
        await Expect(tech.Locator("#ticket-status")).ToHaveTextAsync("Waiting for User");

        await Page.GotoAsync($"{BaseUrl}/Tickets/Details/{id}");
        await Expect(Page.Locator("#timeline")).ToContainTextAsync(explanation);
    }

    // TC-TECH-06: another technician cannot open a ticket that someone else is working on
    [Test]
    public async Task Technician_CannotOpenAnotherTechniciansTicket()
    {
        await LoginAndWaitAsync("emp1@helpdesk.local");
        var id = await SubmitTicketAsync(Page, UniqueTitle("NotYours"));
        await ClaimTicketAsTechAsync(id);

        var secondEmail = await CreateSecondTechnicianAsync();
        var second = await OpenLoggedInPageAsync(secondEmail, TempPassword);

        var response = await second.GotoAsync($"{BaseUrl}/Staff/Details/{id}");

        Assert.That(response!.Status, Is.EqualTo(404));
    }

    // TC-TECH-07: the assigned list can be sorted by date and priority
    [Test]
    public async Task QueueList_CanBeSortedByDateAndPriority()
    {
        var token = Guid.NewGuid().ToString("N")[..8];
        var lowTitle = $"{token}-low";
        var critTitle = $"{token}-crit";

        await LoginAndWaitAsync("emp1@helpdesk.local");
        await SubmitTicketAsync(Page, lowTitle, priority: "Low");
        await SubmitTicketAsync(Page, critTitle, priority: "Critical");

        var tech = await OpenLoggedInPageAsync("tech1@helpdesk.local");
        await tech.GotoAsync($"{BaseUrl}/Staff?View=Queue");
        await tech.GetByLabel("Search", new() { Exact = true }).FillAsync(token);

        var firstRow = tech.Locator("#ticket-table tbody tr").First;

        // Default order is most urgent first.
        await Expect(firstRow).ToContainTextAsync(critTitle);

        await tech.GetByLabel("Sort by").SelectOptionAsync(new SelectOptionValue { Label = "Oldest first" });
        await Expect(firstRow).ToContainTextAsync(lowTitle);

        await tech.GetByLabel("Sort by").SelectOptionAsync(new SelectOptionValue { Label = "Priority (most urgent first)" });
        await Expect(firstRow).ToContainTextAsync(critTitle);
    }

    // TC-TECH-08: technicians do not get administrator controls
    [Test]
    public async Task Technician_DoesNotSeeAdministratorControls()
    {
        await LoginAndWaitAsync("emp1@helpdesk.local");
        var id = await SubmitTicketAsync(Page, UniqueTitle("NoAdmin"));
        var tech = await ClaimTicketAsTechAsync(id);

        await Expect(tech.GetByRole(AriaRole.Button, new() { Name = "Assign ticket" })).ToHaveCountAsync(0);
        await Expect(tech.GetByRole(AriaRole.Button, new() { Name = "Delete ticket" })).ToHaveCountAsync(0);
        await Expect(tech.GetByRole(AriaRole.Button, new() { Name = "Close ticket" })).ToHaveCountAsync(0);
    }
}