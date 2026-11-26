namespace HelpDesk.Tests.E2E.Tests.Admin;

[TestFixture]
[Category("admin")]
public class AdminTests : BaseTest
{
    [Test]
    [Description("TC-ADM-01: administrator creates a technician, who can then log in and sees the queue")]
    public async Task Administrator_CanCreateTechnician_WhoCanLogIn()
    {
        var email = UniqueEmail("tech");
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);
        await CreateUserAsync(admin, email, "Technician");

        await users.NavigateAsync(email);
        await Expect(users.Row(email)).ToContainTextAsync("Technician");

        var tech = await OpenLoggedInPageAsync(email, TestConfig.TempPassword);
        await Expect(tech.GetByRole(AriaRole.Link, new() { Name = "Ticket Queue", Exact = true })).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-ADM-02: client-side validation on the create-user page")]
    public async Task CreateUser_WithEmptyForm_ShowsValidationMessages()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);
        await users.NavigateToCreateAsync();
        await users.ClickCreateAsync();

        await Expect(admin.GetByText("Full name is required.")).ToBeVisibleAsync();
        await Expect(admin.GetByText("Email address is required.")).ToBeVisibleAsync();
        await Expect(admin.GetByText("Please select a department.")).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-ADM-02b: the role rule is enforced by the server")]
    public async Task CreateUser_WithoutRole_ShowsServerValidationMessage()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);
        await users.NavigateToCreateAsync();

        // Fill everything correctly so the browser lets the form through to the server.
        await users.FillCreateFormAsync(UniqueEmail("norole"), "Sales", "No Role Tester");
        await users.SetRoleAsync("Employee", false);
        await users.ClickCreateAsync();

        await Expect(admin.GetByText("Select at least one role.")).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-ADM-03: a deactivated user can no longer log in")]
    public async Task DeactivatedUser_CannotLogIn()
    {
        var email = UniqueEmail("off");
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);
        await CreateUserAsync(admin, email, "Employee");

        await users.OpenEditAsync(email);
        await users.ActiveCheckbox.UncheckAsync();
        await users.SaveChangesAsync();
        await Expect(users.SuccessMessage).ToContainTextAsync("was updated");

        var user = await OpenLoginAttemptPageAsync(email, TestConfig.TempPassword);
        await Expect(user.GetByText("Invalid email or password")).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-ADM-04: an administrator cannot deactivate their own account")]
    public async Task Administrator_CannotDeactivateOwnAccount()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);

        await users.OpenEditAsync(TestConfig.AdminEmail);
        await users.ActiveCheckbox.UncheckAsync();
        await users.SaveChangesAsync();

        await Expect(admin.GetByText("You cannot deactivate your own account.")).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-ADM-05: password reset lets the user log in with the new password")]
    public async Task Administrator_CanResetPassword()
    {
        var email = UniqueEmail("reset");
        const string newPassword = "Fresh@67890";

        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);
        await CreateUserAsync(admin, email, "Employee");

        await users.ResetPasswordAsync(email, newPassword);
        await Expect(users.SuccessMessage).ToContainTextAsync("was reset");

        var user = await OpenLoggedInPageAsync(email, newPassword);
        await Expect(new LoginPage(user).LogoutButton).ToBeVisibleAsync();
    }

    // Categories and the deleted-tickets page have no page objects yet, so these tests
    // still use raw locators (see "What's left" in the notes below).
    [Test]
    [Description("TC-ADM-06: category CRUD")]
    public async Task Administrator_CanCreateEditAndDeleteCategory()
    {
        var name = UniqueTitle("Cat");
        var renamed = UniqueTitle("Renamed");

        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await admin.GotoAsync($"{TestConfig.BaseUrl}/AdminCategories/Create");
        await admin.GetByLabel("Name", new() { Exact = true }).FillAsync(name);
        await admin.GetByRole(AriaRole.Button, new() { Name = "Create category" }).ClickAsync();
        await Expect(admin.Locator("#category-table")).ToContainTextAsync(name);

        await admin.GetByRole(AriaRole.Row, new() { Name = name }).GetByRole(AriaRole.Link, new() { Name = "Edit" }).ClickAsync();
        await admin.GetByLabel("Name", new() { Exact = true }).FillAsync(renamed);
        await admin.GetByRole(AriaRole.Button, new() { Name = "Save changes" }).ClickAsync();
        await Expect(admin.Locator("#category-table")).ToContainTextAsync(renamed);

        admin.Dialog += async (_, dialog) => await dialog.AcceptAsync();
        await admin.GetByRole(AriaRole.Row, new() { Name = renamed }).GetByRole(AriaRole.Button, new() { Name = "Delete" }).ClickAsync();
        await Expect(admin.Locator("#category-table")).Not.ToContainTextAsync(renamed);
    }

    [Test]
    [Description("TC-ADM-07: a category used by a ticket cannot be deleted")]
    public async Task CategoryInUse_CannotBeDeleted()
    {
        var name = UniqueTitle("InUse");

        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await admin.GotoAsync($"{TestConfig.BaseUrl}/AdminCategories/Create");
        await admin.GetByLabel("Name", new() { Exact = true }).FillAsync(name);
        await admin.GetByRole(AriaRole.Button, new() { Name = "Create category" }).ClickAsync();

        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await SubmitTicketAsync(Page, UniqueTitle("UsesCategory"), category: name);

        admin.Dialog += async (_, dialog) => await dialog.AcceptAsync();
        await admin.GotoAsync($"{TestConfig.BaseUrl}/AdminCategories");
        await admin.GetByRole(AriaRole.Row, new() { Name = name }).GetByRole(AriaRole.Button, new() { Name = "Delete" }).ClickAsync();

        await Expect(admin.Locator("#status-error")).ToContainTextAsync("cannot be deleted");
        await Expect(admin.Locator("#category-table")).ToContainTextAsync(name);
    }

    [Test]
    [Description("TC-ADM-08: soft delete hides a ticket, restore brings it back")]
    public async Task DeletedTicket_IsHiddenAndCanBeRestored()
    {
        var title = UniqueTitle("Deletable");
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, title);

        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var staff = new StaffTicketPage(admin);
        await staff.NavigateAsync(id);
        await staff.DeleteAsync();
        await Expect(staff.SuccessMessage).ToContainTextAsync("was deleted");

        var hidden = await TicketDetailsPage.NavigateAsync(id);
        Assert.That(hidden!.Status, Is.EqualTo(404));

        await admin.GotoAsync($"{TestConfig.BaseUrl}/AdminTickets/Deleted");
        await admin.GetByRole(AriaRole.Row, new() { Name = title }).GetByRole(AriaRole.Button, new() { Name = "Restore" }).ClickAsync();
        await Expect(admin.Locator("#status-success")).ToContainTextAsync("was restored");

        var visible = await TicketDetailsPage.NavigateAsync(id);
        Assert.That(visible!.Status, Is.EqualTo(200));
    }

    [Test]
    [Description("TC-ADM-09: technicians cannot open administration pages")]
    public async Task Technician_CannotOpenUserAdministration()
    {
        var tech = await OpenLoggedInPageAsync(TestConfig.TechnicianEmail);
        await new AdminUsersPage(tech).NavigateAsync();

        await Expect(tech).ToHaveURLAsync(new Regex("AccessDenied"));
    }

    [Test]
    [Description("TC-ADM-10: changing a user's roles ends their existing session (no stale privileges)")]
    public async Task RoleChange_EndsTheUsersExistingSession()
    {
        var email = UniqueEmail("demote");
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);
        await CreateUserAsync(admin, email, "Technician");

        var tech = await OpenLoggedInPageAsync(email, TestConfig.TempPassword);
        var techList = new TicketListPage(tech);
        await techList.OpenStaffHomeAsync();
        await Expect(tech.GetByRole(AriaRole.Heading, new() { Name = "Ticket queue" })).ToBeVisibleAsync();

        // The administrator demotes the technician to Employee.
        await users.OpenEditAsync(email);
        await users.SetRoleAsync("Technician", false);
        await users.SetRoleAsync("Employee", true);
        await users.SaveChangesAsync();
        await Expect(users.SuccessMessage).ToContainTextAsync("was updated");

        // The old session must not open staff pages any more.
        await techList.OpenStaffHomeAsync();
        await Expect(tech).ToHaveURLAsync(new Regex("Account/Login"));
    }
}