using System.Text.RegularExpressions;
using Microsoft.Playwright;
using NUnit.Framework;

namespace HelpDesk.Tests.E2E;

[TestFixture]
public class EmployeeModuleTests : E2ETestBase
{
    // TC-EMP-01: employees land on their dashboard after logging in
    [Test]
    public async Task Employee_LandsOnDashboardAfterLogin()
    {
        await LoginAndWaitAsync("emp1@helpdesk.local");

        await Expect(Page).ToHaveURLAsync(new Regex("/Dashboard"));
        await Expect(Page.Locator("#dashboard-title")).ToContainTextAsync("Welcome back");
    }

    // TC-EMP-02: the quick action opens the submit form
    [Test]
    public async Task Dashboard_QuickAction_OpensSubmitForm()
    {
        await LoginAndWaitAsync("emp1@helpdesk.local");
        await Page.Locator("#quick-submit").ClickAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("/Tickets/Create"));
    }

    // TC-EMP-03: a new employee sees an empty dashboard (no data leaks from other users)
    [Test]
    public async Task NewEmployee_SeesEmptyDashboard()
    {
        await RegisterNewEmployeeAsync(Page);

        await Expect(Page).ToHaveURLAsync(new Regex("/Dashboard"));
        await Expect(Page.Locator("#stat-total")).ToHaveTextAsync("0");
        await Expect(Page.Locator("#stat-open")).ToHaveTextAsync("0");
        await Expect(Page.Locator("#no-tickets-yet")).ToBeVisibleAsync();
    }

    // TC-EMP-04: the dashboard shows only the signed-in employee's own tickets
    [Test]
    public async Task Dashboard_ShowsOnlyOwnTickets()
    {
        var title = UniqueTitle("OnlyMine");
        await LoginAndWaitAsync("emp1@helpdesk.local");
        await SubmitTicketAsync(Page, title);

        await Page.GetByRole(AriaRole.Button, new() { Name = "Log out" }).ClickAsync();
        await RegisterNewEmployeeAsync(Page);

        await Expect(Page.Locator("#stat-total")).ToHaveTextAsync("0");
        await Expect(Page.Locator("body")).Not.ToContainTextAsync(title);
    }

    // TC-EMP-05: the dashboard counts follow a ticket through its lifecycle
    [Test]
    public async Task Dashboard_CountsFollowTheTicketLifecycle()
    {
        await RegisterNewEmployeeAsync(Page);

        var title = UniqueTitle("Lifecycle");
        var id = await SubmitTicketAsync(Page, title);
        await SubmitTicketAsync(Page, UniqueTitle("Second"));

        await Page.GotoAsync($"{BaseUrl}/Dashboard");
        await Expect(Page.Locator("#stat-total")).ToHaveTextAsync("2");
        await Expect(Page.Locator("#stat-open")).ToHaveTextAsync("2");
        await Expect(Page.Locator("#stat-inprogress")).ToHaveTextAsync("0");
        await Expect(Page.Locator("#stat-resolved")).ToHaveTextAsync("0");

        var tech = await ClaimTicketAsTechAsync(id);
        await Page.GotoAsync($"{BaseUrl}/Dashboard");
        await Expect(Page.Locator("#stat-open")).ToHaveTextAsync("1");
        await Expect(Page.Locator("#stat-inprogress")).ToHaveTextAsync("1");

        await ResolveTicketAsTechAsync(tech, "Restarted the service and verified it works.");
        await Page.GotoAsync($"{BaseUrl}/Dashboard");
        await Expect(Page.Locator("#stat-inprogress")).ToHaveTextAsync("0");
        await Expect(Page.Locator("#stat-resolved")).ToHaveTextAsync("1");
        await Expect(Page.Locator("#attention-list")).ToContainTextAsync(title);

        await Page.GotoAsync($"{BaseUrl}/Tickets/Details/{id}");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Yes, it is fixed" }).ClickAsync();
        await Expect(Page.Locator("#ticket-status")).ToHaveTextAsync("Closed");

        await Page.GotoAsync($"{BaseUrl}/Dashboard");
        await Expect(Page.Locator("#stat-resolved")).ToHaveTextAsync("0");
        await Expect(Page.Locator("#stat-total")).ToHaveTextAsync("2");
    }

    // TC-EMP-06: the list shows the assigned technician
    [Test]
    public async Task MyTickets_ShowsAssignedTechnician()
    {
        await RegisterNewEmployeeAsync(Page);
        var id = await SubmitTicketAsync(Page, UniqueTitle("Tech"));

        await Page.GotoAsync($"{BaseUrl}/Tickets");
        await Expect(Page.Locator("#ticket-table")).ToContainTextAsync("Not yet assigned");

        await ClaimTicketAsTechAsync(id);

        await Page.GotoAsync($"{BaseUrl}/Tickets");
        await Expect(Page.Locator("#ticket-table")).ToContainTextAsync("Juan dela Cruz");
    }

    // TC-EMP-07: sorting reorders the list without a page reload
    [Test]
    public async Task MyTickets_CanBeSortedByPriority()
    {
        await RegisterNewEmployeeAsync(Page);

        var critical = UniqueTitle("CritOne");
        var low = UniqueTitle("LowOne");
        await SubmitTicketAsync(Page, critical, priority: "Critical");
        await SubmitTicketAsync(Page, low, priority: "Low");

        await Page.GotoAsync($"{BaseUrl}/Tickets");
        var firstRow = Page.Locator("#ticket-table tbody tr").First;

        // Default order is newest first, so the Low ticket (submitted last) is on top.
        await Expect(firstRow).ToContainTextAsync(low);

        await Page.EvaluateAsync("window.__ajaxMarker = 'still-here'");
        await Page.GetByLabel("Sort by").SelectOptionAsync(new SelectOptionValue { Label = "Priority (most urgent first)" });

        await Expect(firstRow).ToContainTextAsync(critical);
        Assert.That(await Page.EvaluateAsync<string>("window.__ajaxMarker"), Is.EqualTo("still-here"));
    }

    // TC-EMP-08: resolution details appear in their own panel, and the employee has no resolve control
    [Test]
    public async Task ResolvedTicket_ShowsResolutionPanel_WithoutResolveControl()
    {
        await RegisterNewEmployeeAsync(Page);
        var id = await SubmitTicketAsync(Page, UniqueTitle("Panel"));

        var tech = await ClaimTicketAsTechAsync(id);
        var notes = $"Replaced the faulty cable {Guid.NewGuid().ToString("N")[..6]}.";
        await ResolveTicketAsTechAsync(tech, notes);

        await Page.GotoAsync($"{BaseUrl}/Tickets/Details/{id}");
        await Expect(Page.Locator("#resolution-panel")).ToContainTextAsync(notes);
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Resolve ticket" })).ToHaveCountAsync(0);
    }

    // TC-EMP-09: employees cannot reach the staff version of their own ticket
    [Test]
    public async Task Employee_CannotOpenStaffTicketPage()
    {
        await RegisterNewEmployeeAsync(Page);
        var id = await SubmitTicketAsync(Page, UniqueTitle("NoStaff"));

        await Page.GotoAsync($"{BaseUrl}/Staff/Details/{id}");

        await Expect(Page).ToHaveURLAsync(new Regex("AccessDenied"));
    }

    // TC-EMP-10: an employee cannot edit a ticket once IT has taken it
    [Test]
    public async Task Employee_CannotEditTicketAfterItIsAssigned()
    {
        await RegisterNewEmployeeAsync(Page);
        var id = await SubmitTicketAsync(Page, UniqueTitle("Locked"));
        await ClaimTicketAsTechAsync(id);

        await Page.GotoAsync($"{BaseUrl}/Tickets/Edit/{id}");

        await Expect(Page).ToHaveURLAsync(new Regex($"/Tickets/Details/{id}"));
        await Expect(Page.Locator("#status-error")).ToContainTextAsync("can no longer be edited");
    }
}