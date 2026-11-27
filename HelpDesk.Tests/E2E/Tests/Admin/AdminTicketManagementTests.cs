namespace HelpDesk.Tests.E2E.Tests.Admin;

[TestFixture]
[Category("admin")]
public class AdminTicketManagementTests : BaseTest
{
    private static string AllTicketsUrl(string title, string extra = "") =>
        $"{TestConfig.BaseUrl}/Staff?View=All&Search={Uri.EscapeDataString(title)}{extra}";

    [Test]
    [Description("TC-ADM-60: all tickets can be searched by title and by number, and filtered by priority")]
    public async Task AllTickets_CanBeSearchedAndFiltered()
    {
        var title = UniqueTitle("AllTickets");
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, title, priority: "Medium");

        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);

        await admin.GotoAsync(AllTicketsUrl(title));
        await Expect(admin.GetByText(title).First).ToBeVisibleAsync();

        await admin.GotoAsync(AllTicketsUrl($"HD-{id:D6}"));
        await Expect(admin.GetByText(title).First).ToBeVisibleAsync();

        // The ticket is Medium, so filtering to Critical (PriorityId=1) must hide it.
        await admin.GotoAsync(AllTicketsUrl(title, "&PriorityId=1"));
        await Expect(admin.GetByText(title)).ToHaveCountAsync(0);
    }

    [Test]
    [Description("TC-ADM-61: a new ticket is in the unassigned queue until it is assigned")]
    public async Task NewTicket_LeavesQueueWhenAssigned()
    {
        var title = UniqueTitle("QueueTicket");
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, title);

        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var queueUrl = $"{TestConfig.BaseUrl}/Staff?View=Queue&Search={Uri.EscapeDataString(title)}";

        await admin.GotoAsync(queueUrl);
        await Expect(admin.GetByText(title).First).ToBeVisibleAsync();

        var staff = new StaffTicketPage(admin);
        await staff.NavigateAsync(id);
        await staff.AssignAsync(TestConfig.TechnicianName);
        await Expect(staff.SuccessMessage).ToContainTextAsync("was assigned");

        await admin.GotoAsync(queueUrl);
        await Expect(admin.GetByText(title)).ToHaveCountAsync(0);

        await admin.GotoAsync(AllTicketsUrl(title));
        await Expect(admin.GetByText(title).First).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-ADM-62: assign, then reassign, and the history keeps both technicians")]
    public async Task Assign_ThenReassign_KeepsFullHistory()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var second = UniqueTitle("Second");
        var techs = new AdminTechniciansPage(admin);
        await techs.CreateAsync(second, UniqueEmail("second"));
        await Expect(techs.SuccessMessage).ToContainTextAsync("was created");

        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("Reassign"));

        var staff = new StaffTicketPage(admin);
        await staff.NavigateAsync(id);
        await staff.AssignAsync(TestConfig.TechnicianName);
        await Expect(staff.SuccessMessage).ToContainTextAsync("was assigned");
        await Expect(staff.Status).ToHaveTextAsync("In Progress");
        await Expect(staff.AssignedTo).ToContainTextAsync(TestConfig.TechnicianName);

        await staff.AssignAsync(second);
        await Expect(staff.SuccessMessage).ToContainTextAsync("was assigned");
        await Expect(staff.AssignedTo).ToContainTextAsync(second);
        await Expect(staff.AssignmentHistory).ToContainTextAsync(TestConfig.TechnicianName);
        await Expect(staff.AssignmentHistory).ToContainTextAsync(second);
        await Expect(staff.Timeline).ToContainTextAsync("Reassigned from");
    }

    [Test]
    [Description("TC-ADM-63: assigning a ticket to its current technician is refused")]
    public async Task AssigningToSameTechnician_IsRefused()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("SameTech"));

        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var staff = new StaffTicketPage(admin);
        await staff.NavigateAsync(id);
        await staff.AssignAsync(TestConfig.TechnicianName);
        await Expect(staff.SuccessMessage).ToContainTextAsync("was assigned");

        await staff.AssignAsync(TestConfig.TechnicianName);
        await Expect(staff.ErrorMessage).ToContainTextAsync("already assigned to that technician");
    }

    [Test]
    [Description("TC-ADM-64: an administrator can change the status of an assigned ticket")]
    public async Task Administrator_CanMarkAssignedTicketWaitingForUser()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("WaitingTicket"));

        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var staff = new StaffTicketPage(admin);
        await staff.NavigateAsync(id);
        await staff.AssignAsync(TestConfig.TechnicianName);
        await Expect(staff.Status).ToHaveTextAsync("In Progress");

        await staff.MarkWaitingForUserAsync("Please send a screenshot of the error.");
        await Expect(staff.Status).ToHaveTextAsync("Waiting for User");
        await Expect(staff.Timeline).ToContainTextAsync("Status changed from In Progress to Waiting for User");
    }

    [Test]
    [Description("TC-ADM-65: technicians do not get the assign control")]
    public async Task Technician_HasNoAssignControl()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("NoAssign"));

        var tech = await OpenLoggedInPageAsync(TestConfig.TechnicianEmail);
        var staff = new StaffTicketPage(tech);
        await staff.NavigateAsync(id);
        await Expect(staff.AssignButton).ToHaveCountAsync(0);
    }
}