namespace HelpDesk.Tests.E2E.Tests.TestPlan;

[TestFixture]
[Category("F-05")]
public class F05_AdminUserManagementTests : BaseTest
{
    [Test]
    [Description("TC-41: Create an Employee account.")]
    public async Task TC41_CreateUser_WithValidDetails_CreatesAccountThatCanLogIn()
    {
        var token = TestData.Token();
        var fullName = $"QA User {token}";
        var email = $"qa.{token}@helpdesk.local";
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);

        await users.NavigateToCreateAsync();
        await users.FillCreateFormAsync(email, "Sales", fullName);
        await users.ClickCreateAsync();

        await Expect(users.SuccessMessage).ToContainTextAsync($"The account for {fullName} was created.");
        await users.NavigateAsync(email);
        await users.AssertUserRowAsync(email, "Employee", "Active");

        var employee = await OpenLoggedInPageAsync(email, TestConfig.TempPassword);
        await Expect(new LoginPage(employee).LogoutButton).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-42: Create a user with an email address that is already registered.")]
    public async Task TC42_CreateUser_WithExistingEmail_IsRejected()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);

        await users.NavigateToCreateAsync();
        await users.FillCreateFormAsync(TestConfig.EmployeeEmail, "Sales", "QA Duplicate");
        await users.ClickCreateAsync();

        await Expect(users.CreateFormHeading).ToBeVisibleAsync();
        await Expect(admin.GetByText(new Regex("already taken|already in use", RegexOptions.IgnoreCase))).ToBeVisibleAsync();

        await users.NavigateAsync(TestConfig.EmployeeEmail);
        await Expect(users.Row(TestConfig.EmployeeEmail)).ToHaveCountAsync(1);
    }

    [Test]
    [Description("TC-43: Create a user with no role selected.")]
    public async Task TC43_CreateUser_WithoutRole_IsRejected()
    {
        var email = UniqueEmail("norole");
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);

        await users.NavigateToCreateAsync();
        await users.FillCreateFormAsync(email, "Sales", "No Role Tester");
        await users.SetRoleAsync("Employee", false);
        await Expect(users.RoleCheckbox("Employee")).Not.ToBeCheckedAsync();
        await users.ClickCreateAsync();

        await Expect(admin.GetByText("Select at least one role.", new() { Exact = true })).ToBeVisibleAsync();
        await users.NavigateAsync(email);
        await Expect(admin.GetByText("No users match your search.")).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-44: Create a Technician and compare the stored details with the input.")]
    public async Task TC44_CreateTechnician_StoresDetailsAccurately()
    {
        var token = TestData.Token();
        var fullName = $"QA Tech {token}";
        var email = $"tech.{token}@helpdesk.local";
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);

        await users.CreateTechnicianAsync(email, fullName, "Finance", "Network support");
        await Expect(users.SuccessMessage).ToContainTextAsync($"The account for {fullName} was created.");

        await users.OpenDetailsAsync(email);
        await Expect(users.UserName).ToHaveTextAsync(fullName);
        await Expect(users.UserEmail).ToHaveTextAsync(email);
        await Expect(users.UserRoles).ToContainTextAsync("Technician");
        await Expect(users.Status).ToContainTextAsync("Active");
        await Expect(admin.Locator("body")).ToContainTextAsync("Finance");
        await Expect(users.TechnicianSection).ToContainTextAsync("Network support");
        await Expect(users.TechnicianSection).ToContainTextAsync("Yes");
    }

    [Test]
    [Description("TC-45: Edit a user's full name and department.")]
    public async Task TC45_EditUser_ChangesNameAndDepartment()
    {
        var email = UniqueEmail("rename");
        var originalName = $"QA Edit {TestData.Token()}";
        var newName = $"QA Renamed {TestData.Token()}";
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);

        await users.CreateAsync(email, "Employee", "Sales", originalName);
        await users.OpenEditAsync(email);
        await users.FillEditAsync(newName, "HR");
        await users.SaveChangesAsync();

        await Expect(users.SuccessMessage).ToContainTextAsync($"The account for {newName} was updated.");
        await users.NavigateAsync(email);
        await Expect(users.Row(email)).ToContainTextAsync(newName);

        await users.OpenDetailsAsync(email);
        await Expect(users.UserName).ToHaveTextAsync(newName);
        await users.AssertDepartmentAsync("HR");
    }

    [Test]
    [Description("TC-46: Deactivate a user who is currently logged in.")]
    public async Task TC46_DeactivateUser_EndsActiveSessionImmediately()
    {
        var email = UniqueEmail("deactivate");
        var fullName = $"QA Deactivate {TestData.Token()}";
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);

        await users.CreateAsync(email, "Employee", "Sales", fullName);
        var employee = await OpenLoggedInPageAsync(email, TestConfig.TempPassword);
        await employee.GotoAsync($"{TestConfig.BaseUrl}/Tickets");
        await Expect(employee).ToHaveURLAsync(new Regex("/Tickets"));

        await users.OpenEditAsync(email);
        await users.ActiveCheckbox.UncheckAsync();
        await users.SaveChangesAsync();
        await Expect(users.SuccessMessage).ToContainTextAsync("was updated");
        await users.NavigateAsync(email);
        await users.AssertUserRowAsync(email, "Employee", "Inactive");

        await employee.GotoAsync($"{TestConfig.BaseUrl}/Tickets");
        await Expect(employee).ToHaveURLAsync(new Regex("Account/Login"));

        var loginAttempt = await OpenLoginAttemptPageAsync(email, TestConfig.TempPassword);
        await Expect(new LoginPage(loginAttempt).FailedLoginMessage).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-47: An administrator tries to deactivate their own account.")]
    public async Task TC47_DeactivateUser_OwnAccount_IsRejected()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);

        await users.OpenEditAsync(TestConfig.AdminEmail);
        await users.ActiveCheckbox.UncheckAsync();
        await users.SaveChangesAsync();

        await Expect(admin.GetByText("You cannot deactivate your own account.", new() { Exact = true })).ToBeVisibleAsync();
        await users.NavigateAsync(TestConfig.AdminEmail);
        await users.AssertUserRowAsync(TestConfig.AdminEmail, "Administrator", "Active");
        await Expect(users.LogoutButton).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-48: Reset a user's password.")]
    public async Task TC48_ResetPassword_NewPasswordWorks_OldPasswordFails()
    {
        var email = UniqueEmail("reset");
        var fullName = $"QA Reset {TestData.Token()}";
        const string newPassword = "Reset@12345";
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);

        await users.CreateAsync(email, "Employee", "Sales", fullName);
        await users.ResetPasswordAsync(email, newPassword);
        await Expect(users.SuccessMessage).ToContainTextAsync(
            $"The password for {fullName} was reset. Ask them to change it after logging in.");

        var oldAttempt = await OpenLoginAttemptPageAsync(email, TestConfig.TempPassword);
        await Expect(new LoginPage(oldAttempt).FailedLoginMessage).ToBeVisibleAsync();

        var newLogin = await OpenLoggedInPageAsync(email, newPassword);
        await Expect(new LoginPage(newLogin).LogoutButton).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-49: Deactivate a technician who still has an active ticket.")]
    public async Task TC49_DeactivateTechnician_WithActiveTicket_IsRejected()
    {
        var technicianEmail = UniqueEmail("techbusy");
        var technicianName = $"QA Busy Tech {TestData.Token()}";
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);

        await users.CreateTechnicianAsync(technicianEmail, technicianName, "IT Support", "Network support");

        var employee = await OpenLoggedInPageAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Busy technician");
        var ticketId = await SubmitTicketAsync(employee, title);

        var technician = await OpenLoggedInPageAsync(technicianEmail, TestConfig.TempPassword);
        var staff = new StaffTicketPage(technician);
        await staff.NavigateAsync(ticketId);
        await staff.ClaimAsync();
        await Expect(staff.Status).ToHaveTextAsync("In Progress");
        await Expect(staff.AssignedTo).ToHaveTextAsync(technicianName);

        await users.OpenEditAsync(technicianEmail);
        await users.ActiveCheckbox.UncheckAsync();
        await users.SaveChangesAsync();

        await Expect(admin.GetByText(
            "This technician still has 1 active ticket(s). Reassign them before deactivating or removing the Technician role.",
            new() { Exact = true })).ToBeVisibleAsync();
        await users.NavigateAsync(technicianEmail);
        await users.AssertUserRowAsync(technicianEmail, "Technician", "Active");
    }

    [Test]
    [Description("TC-50: A non-administrator opens the user administration page.")]
    public async Task TC50_UserAdministration_IsRestrictedToAdministrators()
    {
        var employee = await OpenLoggedInPageAsync(TestConfig.EmployeeEmail);
        await employee.GotoAsync($"{TestConfig.BaseUrl}/AdminUsers");
        await Expect(employee).ToHaveURLAsync(new Regex("AccessDenied"));

        var technician = await OpenLoggedInPageAsync(TestConfig.TechnicianEmail);
        await technician.GotoAsync($"{TestConfig.BaseUrl}/AdminUsers");
        await Expect(technician).ToHaveURLAsync(new Regex("AccessDenied"));

        await Expect(employee.GetByRole(AriaRole.Main)
            .GetByRole(AriaRole.Heading, new() { Name = "Access denied", Exact = true }))
            .ToBeVisibleAsync();

        await Expect(technician.GetByRole(AriaRole.Main)
            .GetByRole(AriaRole.Heading, new() { Name = "Access denied", Exact = true }))
            .ToBeVisibleAsync();
        await Expect(employee.GetByText("Users", new() { Exact = true })).ToHaveCountAsync(0);
        await Expect(technician.GetByText("Users", new() { Exact = true })).ToHaveCountAsync(0);
    }
}
