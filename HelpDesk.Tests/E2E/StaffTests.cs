using System.Text.RegularExpressions;
using Microsoft.Playwright;
using NUnit.Framework;

namespace HelpDesk.Tests.E2E;

[TestFixture]
public class StaffTests : E2ETestBase
{
    // Claims a ticket as the technician and returns that technician's page.
    private async Task<IPage> ClaimAsTechnicianAsync(int ticketId)
    {
        var tech = await OpenLoggedInPageAsync("tech1@helpdesk.local");
        await tech.GotoAsync($"{BaseUrl}/Staff/Details/{ticketId}");
        await tech.GetByRole(AriaRole.Button, new() { Name = "Claim this ticket" }).ClickAsync();
        await Expect(tech.Locator("#ticket-status")).ToHaveTextAsync("In Progress");
        return tech;
    }

    private Task ResolveAsync(IPage tech, string notes) => ResolveTicketAsTechAsync(tech, notes);

    //private static async Task ResolveAsync(IPage tech, string notes)
    //{
    //    await tech.GetByLabel("Resolution notes").FillAsync(notes);
    //    await tech.GetByRole(AriaRole.Button, new() { Name = "Resolve ticket" }).ClickAsync();
    //    await Expect_StatusAsync(tech, "Resolved");
    //}

    //private static Task Expect_StatusAsync(IPage page, string status) =>
    //    Microsoft.Playwright.Assertions.Expect(page.Locator("#ticket-status")).ToHaveTextAsync(status);

    // TC-STF-01: a new ticket appears in the technician's queue
    [Test]
    public async Task NewTicket_AppearsInTechnicianQueue()
    {
        var title = UniqueTitle("Queue");
        await LoginAndWaitAsync("emp1@helpdesk.local");
        await SubmitTicketAsync(Page, title);

        var tech = await OpenLoggedInPageAsync("tech1@helpdesk.local");
        await tech.GotoAsync($"{BaseUrl}/Staff?View=Queue");
        await tech.GetByLabel("Search", new() { Exact = true }).FillAsync(title);

        await Expect(tech.Locator("#ticket-table")).ToContainTextAsync(title);
    }

    // TC-STF-02: claiming moves the ticket to In Progress and assigns the technician
    [Test]
    public async Task Technician_CanClaimTicket()
    {
        await LoginAndWaitAsync("emp1@helpdesk.local");
        var id = await SubmitTicketAsync(Page, UniqueTitle("Claim"));

        var tech = await ClaimAsTechnicianAsync(id);

        await Expect(tech.Locator("#assigned-to")).ToHaveTextAsync("Juan dela Cruz");
        await Expect(tech.Locator("#assignment-history")).ToContainTextAsync("Current");
    }

    // TC-STF-03: internal entries are visible to staff but hidden from the requester
    [Test]
    public async Task InternalNote_IsHiddenFromRequester()
    {
        await LoginAndWaitAsync("emp1@helpdesk.local");
        var id = await SubmitTicketAsync(Page, UniqueTitle("Internal"));
        var tech = await ClaimAsTechnicianAsync(id);

        var note = $"Secret diagnosis {Guid.NewGuid().ToString("N")[..8]}";
        await tech.GetByLabel("Entry type").SelectOptionAsync(new SelectOptionValue { Label = "Diagnostic finding (internal)" });
        await tech.GetByLabel("Message to add").FillAsync(note);
        await tech.GetByRole(AriaRole.Button, new() { Name = "Post update" }).ClickAsync();
        await Expect(tech.Locator("#timeline")).ToContainTextAsync(note);
        await Expect(tech.Locator("#timeline")).ToContainTextAsync("Diagnostic finding:");

        await Page.GotoAsync($"{BaseUrl}/Tickets/Details/{id}");
        await Expect(Page.Locator("#ticket-status")).ToHaveTextAsync("In Progress");
        await Expect(Page.Locator("#timeline")).Not.ToContainTextAsync(note);
    }

    // TC-STF-04: resolution notes are required (form validation)
    [Test]
    public async Task Resolve_WithoutNotes_ShowsValidationMessage()
    {
        await LoginAndWaitAsync("emp1@helpdesk.local");
        var id = await SubmitTicketAsync(Page, UniqueTitle("NoNotes"));
        var tech = await ClaimAsTechnicianAsync(id);

        await tech.GetByRole(AriaRole.Button, new() { Name = "Resolve ticket" }).ClickAsync();

        await Expect(tech.GetByText("Please describe how the problem was resolved.")).ToBeVisibleAsync();
        await Expect(tech.Locator("#ticket-status")).ToHaveTextAsync("In Progress");
        await Expect(tech.GetByText("Please record the troubleshooting steps you took.")).ToBeVisibleAsync();
    }

    // TC-STF-05: full lifecycle from submission to closure
    [Test]
    public async Task Ticket_GoesFromSubmissionToClosure()
    {
        await LoginAndWaitAsync("emp1@helpdesk.local");
        var id = await SubmitTicketAsync(Page, UniqueTitle("Lifecycle"));

        var tech = await ClaimAsTechnicianAsync(id);
        await ResolveAsync(tech, "Restarted the service and confirmed it works.");

        await Page.GotoAsync($"{BaseUrl}/Tickets/Details/{id}");
        await Expect(Page.Locator("#ticket-status")).ToHaveTextAsync("Resolved");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Yes, it is fixed" }).ClickAsync();
        await Expect(Page.Locator("#ticket-status")).ToHaveTextAsync("Closed");

        await tech.ReloadAsync();
        await Expect(tech.Locator("#ticket-status")).ToHaveTextAsync("Closed");
        await Expect(tech.Locator("#assignment-history")).Not.ToContainTextAsync("Current");
    }

    // TC-STF-06: requester reopens a resolved ticket
    [Test]
    public async Task Requester_CanReopenResolvedTicket()
    {
        await LoginAndWaitAsync("emp1@helpdesk.local");
        var id = await SubmitTicketAsync(Page, UniqueTitle("Reopen"));

        var tech = await ClaimAsTechnicianAsync(id);
        await ResolveAsync(tech, "Replaced the cable, should work now.");

        await Page.GotoAsync($"{BaseUrl}/Tickets/Details/{id}");
        await Page.GetByLabel("What is still wrong?").FillAsync("The problem came back after ten minutes.");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Reopen ticket" }).ClickAsync();

        await Expect(Page.Locator("#ticket-status")).ToHaveTextAsync("In Progress");
        await Expect(Page.Locator("#timeline")).ToContainTextAsync("The problem came back after ten minutes.");
    }

    // TC-STF-07: an administrator can assign a ticket
    [Test]
    public async Task Administrator_CanAssignTicketToTechnician()
    {
        await LoginAndWaitAsync("emp1@helpdesk.local");
        var id = await SubmitTicketAsync(Page, UniqueTitle("AdminAssign"));

        var admin = await OpenLoggedInPageAsync("admin@helpdesk.local");
        await admin.GotoAsync($"{BaseUrl}/Staff/Details/{id}");
        await admin.GetByLabel("Technician", new() { Exact = true })
            .SelectOptionAsync(new SelectOptionValue { Label = "Juan dela Cruz" });
        await admin.GetByRole(AriaRole.Button, new() { Name = "Assign ticket" }).ClickAsync();

        await Expect(admin.Locator("#ticket-status")).ToHaveTextAsync("In Progress");
        await Expect(admin.Locator("#assigned-to")).ToHaveTextAsync("Juan dela Cruz");
    }

    // TC-STF-08: a technician cannot assign tickets (administrator-only action)
    [Test]
    public async Task Technician_DoesNotSeeAssignForm()
    {
        await LoginAndWaitAsync("emp1@helpdesk.local");
        var id = await SubmitTicketAsync(Page, UniqueTitle("NoAssign"));

        var tech = await OpenLoggedInPageAsync("tech1@helpdesk.local");
        await tech.GotoAsync($"{BaseUrl}/Staff/Details/{id}");

        await Expect(tech.GetByRole(AriaRole.Button, new() { Name = "Assign ticket" })).ToHaveCountAsync(0);
        await Expect(tech.GetByRole(AriaRole.Button, new() { Name = "Claim this ticket" })).ToBeVisibleAsync();
    }

    // TC-STF-09: employees cannot open the staff area
    [Test]
    public async Task Employee_CannotOpenStaffQueue()
    {
        await LoginAndWaitAsync("emp1@helpdesk.local");
        await Page.GotoAsync($"{BaseUrl}/Staff");

        await Expect(Page).ToHaveURLAsync(new Regex("AccessDenied"));
    }

    // TC-STF-10: login is required for the staff area
    [Test]
    public async Task AnonymousUser_IsRedirectedFromStaffQueue()
    {
        await Page.GotoAsync($"{BaseUrl}/Staff");

        await Expect(Page).ToHaveURLAsync(new Regex("Account/Login"));
    }
}