namespace HelpDesk.Tests.E2E.Tests.Staff;

[TestFixture]
[Category("staff")]
public class StaffTests : BaseTest
{
    [Test]
    [Description("TC-STF-01: a new ticket appears in the technician's queue")]
    public async Task NewTicket_AppearsInTechnicianQueue()
    {
        var title = UniqueTitle("Queue");
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await SubmitTicketAsync(Page, title);

        var tech = await OpenLoggedInPageAsync(TestConfig.TechnicianEmail);
        var list = new TicketListPage(tech);
        await list.OpenStaffQueueAsync();
        await list.SearchAsync(title);

        await Expect(list.Table).ToContainTextAsync(title);
    }

    [Test]
    [Description("TC-STF-02: claiming moves the ticket to In Progress and assigns the technician")]
    public async Task Technician_CanClaimTicket()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("Claim"));

        var staff = new StaffTicketPage(await ClaimTicketAsTechAsync(id));

        await Expect(staff.AssignedTo).ToHaveTextAsync(TestConfig.TechnicianName);
        await Expect(staff.AssignmentHistory).ToContainTextAsync("Current");
    }

    [Test]
    [Description("TC-STF-03: internal entries are visible to staff but hidden from the requester")]
    public async Task InternalNote_IsHiddenFromRequester()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("Internal"));
        var staff = new StaffTicketPage(await ClaimTicketAsTechAsync(id));

        var note = $"Secret diagnosis {TestData.Token()}";
        await staff.PostUpdateAsync("Diagnostic finding (internal)", note);
        await Expect(staff.Timeline).ToContainTextAsync(note);
        await Expect(staff.Timeline).ToContainTextAsync("Diagnostic finding:");

        await TicketDetailsPage.NavigateAsync(id);
        await Expect(TicketDetailsPage.Status).ToHaveTextAsync("In Progress");
        await Expect(TicketDetailsPage.Timeline).Not.ToContainTextAsync(note);
    }

    // The full empty-form check lives in TC-TECH-04; this one covers the description rule only.
    [Test]
    [Description("TC-STF-04: resolution description is required")]
    public async Task Resolve_WithoutNotes_ShowsValidationMessage()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("NoNotes"));

        var tech = await ClaimTicketAsTechAsync(id);
        var staff = new StaffTicketPage(tech);
        await staff.ClickResolveAsync();

        await Expect(tech.GetByText("Please describe how the problem was resolved.")).ToBeVisibleAsync();
        await Expect(staff.Status).ToHaveTextAsync("In Progress");
    }

    [Test]
    [Description("TC-STF-05: full lifecycle from submission to closure")]
    public async Task Ticket_GoesFromSubmissionToClosure()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("Lifecycle"));

        var tech = await ClaimTicketAsTechAsync(id);
        await ResolveTicketAsTechAsync(tech, "Restarted the service and confirmed it works.");

        await TicketDetailsPage.NavigateAsync(id);
        await Expect(TicketDetailsPage.Status).ToHaveTextAsync("Resolved");
        await TicketDetailsPage.ConfirmFixedAsync();
        await Expect(TicketDetailsPage.Status).ToHaveTextAsync("Closed");

        var staff = new StaffTicketPage(tech);
        await tech.ReloadAsync();
        await Expect(staff.Status).ToHaveTextAsync("Closed");
        await Expect(staff.AssignmentHistory).Not.ToContainTextAsync("Current");
    }

    [Test]
    [Description("TC-STF-06: the requester reopens a resolved ticket")]
    public async Task Requester_CanReopenResolvedTicket()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("Reopen"));

        var tech = await ClaimTicketAsTechAsync(id);
        await ResolveTicketAsTechAsync(tech, "Replaced the cable, should work now.");

        await TicketDetailsPage.NavigateAsync(id);
        await TicketDetailsPage.ReopenAsync("The problem came back after ten minutes.");

        await Expect(TicketDetailsPage.Status).ToHaveTextAsync("In Progress");
        await Expect(TicketDetailsPage.Timeline).ToContainTextAsync("The problem came back after ten minutes.");
    }

    [Test]
    [Description("TC-STF-07: an administrator can assign a ticket")]
    public async Task Administrator_CanAssignTicketToTechnician()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("AdminAssign"));

        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var staff = new StaffTicketPage(admin);
        await staff.NavigateAsync(id);
        await staff.AssignAsync(TestConfig.TechnicianName);

        await Expect(staff.Status).ToHaveTextAsync("In Progress");
        await Expect(staff.AssignedTo).ToHaveTextAsync(TestConfig.TechnicianName);
    }

    [Test]
    [Description("TC-STF-08: a technician cannot assign tickets (administrator-only action)")]
    public async Task Technician_DoesNotSeeAssignForm()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("NoAssign"));

        var tech = await OpenLoggedInPageAsync(TestConfig.TechnicianEmail);
        var staff = new StaffTicketPage(tech);
        await staff.NavigateAsync(id);

        await Expect(staff.AssignButton).ToHaveCountAsync(0);
        await Expect(staff.ClaimButton).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-STF-09: employees cannot open the staff area")]
    public async Task Employee_CannotOpenStaffQueue()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await TicketListPage.OpenStaffHomeAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("AccessDenied"));
    }

    [Test]
    [Description("TC-STF-10: login is required for the staff area")]
    public async Task AnonymousUser_IsRedirectedFromStaffQueue()
    {
        await TicketListPage.OpenStaffHomeAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("Account/Login"));
    }
}