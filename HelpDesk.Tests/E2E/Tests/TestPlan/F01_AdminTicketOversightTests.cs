namespace HelpDesk.Tests.E2E.Tests.TestPlan;

[TestFixture]
[Category("F-01")]
public class F01_AdminTicketOversightTests : BaseTest
{
    [Test]
    [Description("TC-01: Assign a new ticket to an available technician.")]
    public async Task TC01_AssignTicket_ToAvailableTechnician_SetsAssignee()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await TicketCreatePage.SubmitAsync(UniqueTitle("Admin assign"), "Hardware", "Medium");

        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var staff = new StaffTicketPage(admin);
        await staff.NavigateAsync(id);
        await staff.AssignAsync(TestConfig.TechnicianName);

        await Expect(staff.AssignedTo).ToHaveTextAsync(TestConfig.TechnicianName);
        await Expect(staff.Status).ToHaveTextAsync("In Progress");
    }

    [Test]
    [Description("TC-02: Reject assigning the same technician twice.")]
    public async Task TC02_AssignTicket_ToSameTechnicianAgain_IsRejected()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await TicketCreatePage.SubmitAsync(UniqueTitle("Admin duplicate assign"), "Hardware", "Medium");

        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var staff = new StaffTicketPage(admin);
        await staff.NavigateAsync(id);
        await staff.AssignAsync(TestConfig.TechnicianName);
        await staff.AssignAsync(TestConfig.TechnicianName);

        await Expect(staff.ErrorMessage).ToContainTextAsync("This ticket is already assigned to that technician.");
        await Expect(staff.AssignedTo).ToHaveTextAsync(TestConfig.TechnicianName);
    }

    [Test]
    [Description("TC-03: Close only a resolved ticket.")]
    public async Task TC03_CloseTicket_OnlyResolvedTicketsCanBeClosed()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var resolvedId = await TicketCreatePage.SubmitAsync(UniqueTitle("Admin close resolved"), "Hardware", "Medium");

        var tech = await ClaimTicketAsTechAsync(resolvedId);
        await ResolveTicketAsTechAsync(tech, "Replaced the faulty cable and verified connectivity.", "Faulty cable", "Checked the device and replaced the faulty cable.");

        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var staff = new StaffTicketPage(admin);
        await staff.NavigateAsync(resolvedId);
        await staff.CloseAsync();
        await Expect(staff.Status).ToHaveTextAsync("Closed");

        var inProgressId = await SubmitTicketAsync(Page, UniqueTitle("Admin close in progress"));
        var inProgressTech = await ClaimTicketAsTechAsync(inProgressId);
        await staff.NavigateAsync(inProgressId);
        await Expect(staff.Status).ToHaveTextAsync("In Progress");
        await Expect(staff.CloseButton).ToHaveCountAsync(0);
    }

    [Test]
    [Description("TC-04: Delete a ticket, find it in Deleted, and restore it.")]
    public async Task TC04_DeleteTicket_AppearsInDeletedList_AndCanBeRestored()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Admin delete restore");
        var id = await TicketCreatePage.SubmitAsync(title, "Hardware", "Medium");

        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var staff = new StaffTicketPage(admin);
        await staff.NavigateAsync(id);
        await staff.DeleteAsync();

        await admin.GotoAsync($"{TestConfig.BaseUrl}/AdminTickets/Deleted");
        var deletedRow = admin.Locator("#deleted-table tbody tr", new() { HasText = title });
        await Expect(deletedRow).ToBeVisibleAsync();

        await BasePage.ClickAndConfirmAsync(admin, deletedRow.GetByRole(AriaRole.Button, new() { Name = "Restore", Exact = true }));
        await Expect(deletedRow).ToHaveCountAsync(0);

        await staff.NavigateAsync(id);
        await Expect(staff.Status).ToBeVisibleAsync();
        await Expect(admin).ToHaveURLAsync(new Regex(@"/Staff/Details/\d+"));
    }

    [Test]
    [Description("TC-05: Change priority and record the classification change.")]
    public async Task TC05_Classify_ChangePriority_IsSavedAndRecorded()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await TicketCreatePage.SubmitAsync(UniqueTitle("Admin classify"), "Hardware", "Medium");
        await ClaimTicketAsTechAsync(id);

        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var staff = new StaffTicketPage(admin);
        await staff.NavigateAsync(id);
        await staff.ClassifyAsync("High");

        await Expect(staff.TicketPriority).ToContainTextAsync("High");
        await Expect(staff.Timeline).ToContainTextAsync("Priority changed from Medium to High.");
    }
}
