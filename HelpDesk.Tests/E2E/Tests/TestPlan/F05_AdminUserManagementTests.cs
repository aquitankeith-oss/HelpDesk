namespace HelpDesk.Tests.E2E.Tests.TestPlan;

[TestFixture]
[Category("F-05")]
public class F05_AdminUserManagementTests : BaseTest
{
    [Test]
    [Description("TC-21: Create an employee account that can log in.")]
    public async Task TC21_CreateUser_WithValidDetails_CreatesAccountThatCanLogIn()
    {
        var token = TestData.Token();
        var fullName = $"QA User {token}";
        var email = $"qa.{token}@helpdesk.local";
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);

        await users.CreateAsync(email, "Employee", "Sales", fullName);
        await users.NavigateAsync(email);
        await users.AssertUserRowAsync(email, "Employee", "Active");

        var employee = await OpenLoggedInPageAsync(email, TestConfig.TempPassword);
        await Expect(new LoginPage(employee).LogoutButton).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-22: Deactivate a logged-in user and end its session.")]
    public async Task TC22_DeactivateUser_EndsActiveSessionImmediately()
    {
        var email = UniqueEmail("deactivate");
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);
        await users.CreateAsync(email, "Employee", "Sales", $"QA Deactivate {TestData.Token()}");

        var employee = await OpenLoggedInPageAsync(email, TestConfig.TempPassword);
        await users.OpenEditAsync(email);
        await users.ActiveCheckbox.UncheckAsync();
        await users.SaveChangesAsync();

        await employee.GotoAsync($"{TestConfig.BaseUrl}/Tickets");
        await Expect(employee).ToHaveURLAsync(new Regex("Account/Login"));
    }

    [Test]
    [Description("TC-23: Reset a password and verify old/new login behavior.")]
    public async Task TC23_ResetPassword_NewPasswordWorks_OldPasswordFails()
    {
        var email = UniqueEmail("reset");
        var fullName = $"QA Reset {TestData.Token()}";
        const string newPassword = "Reset@12345";
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);

        await users.CreateAsync(email, "Employee", "Sales", fullName);
        await users.ResetPasswordAsync(email, newPassword);

        var oldAttempt = await OpenLoginAttemptPageAsync(email, TestConfig.TempPassword);
        await Expect(new LoginPage(oldAttempt).FailedLoginMessage).ToBeVisibleAsync();

        var newLogin = await OpenLoggedInPageAsync(email, newPassword);
        await Expect(new LoginPage(newLogin).LogoutButton).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-24: Restrict user administration to administrators.")]
    public async Task TC24_UserAdministration_IsRestrictedToAdministrators()
    {
        var employee = await OpenLoggedInPageAsync(TestConfig.EmployeeEmail);
        await employee.GotoAsync($"{TestConfig.BaseUrl}/AdminUsers");
        await Expect(employee).ToHaveURLAsync(new Regex("AccessDenied"));

        var technician = await OpenLoggedInPageAsync(TestConfig.TechnicianEmail);
        await technician.GotoAsync($"{TestConfig.BaseUrl}/AdminUsers");
        await Expect(technician).ToHaveURLAsync(new Regex("AccessDenied"));

        await Expect(employee.Locator("main").GetByRole(AriaRole.Heading, new() { Name = "Access Denied", Exact = true })).ToBeVisibleAsync();
        await Expect(technician.Locator("main").GetByRole(AriaRole.Heading, new() { Name = "Access Denied", Exact = true })).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-25: Reject creation of a user with an existing email.")]
    public async Task TC25_CreateUser_WithExistingEmail_IsRejected()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);

        await users.SubmitDuplicateAsync("employee@helpdesk.com", "QA Duplicate", "Sales", "Temp@12345");

        await Expect(admin).ToHaveURLAsync(new Regex(@"/AdminUsers/Create"));
        await Expect(admin.Locator("main")).ToContainTextAsync("Username 'employee@helpdesk.com' is already taken.");
        await Expect(users.CreateFormHeading).ToBeVisibleAsync();

        await users.NavigateAsync("employee@helpdesk.com");
        await Expect(admin.Locator("#user-table tbody tr")).ToHaveCountAsync(1);
    }
}
