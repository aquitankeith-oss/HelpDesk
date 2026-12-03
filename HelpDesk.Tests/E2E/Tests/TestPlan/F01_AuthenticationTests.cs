namespace HelpDesk.Tests.E2E.Tests.TestPlan;

[TestFixture]
[Category("F-01")]
public class F01_AuthenticationTests : BaseTest
{
    [Test]
    [Description("TC-01: Register with valid details and an 8-character password.")]
    public async Task TC01_Register_WithValidDetails_CreatesEmployeeAndSignsIn()
    {
        var token = TestData.Token();
        var fullName = $"QA Tester {token}";
        var email = $"reg.{token}@helpdesk.local";

        await RegisterPage.NavigateAsync();
        await Expect(RegisterPage.FormHeading).ToBeVisibleAsync();
        await Expect(RegisterPage.SubmitButton).ToBeVisibleAsync();

        await RegisterPage.FillAsync(fullName, email, "Sales", "Abcd@123", "Abcd@123");
        await Expect(RegisterPage.FullName).ToHaveValueAsync(fullName);
        await Expect(RegisterPage.Email).ToHaveValueAsync(email);
        await Expect(RegisterPage.Password).ToHaveValueAsync("Abcd@123");
        await Expect(RegisterPage.ConfirmPassword).ToHaveValueAsync("Abcd@123");
        await RegisterPage.AssertDepartmentAsync("Sales");
        await RegisterPage.SubmitAsync();

        await Expect(RegisterPage.LogoutButton).ToBeVisibleAsync();

        var profile = new ProfilePage(Page);
        await profile.NavigateAsync();
        await profile.AssertProfileAsync(fullName, email, "Sales");
    }

    [Test]
    [Description("TC-02: Register with an email that already exists.")]
    public async Task TC02_Register_WithExistingEmail_IsRejected()
    {
        await RegisterPage.NavigateAsync();
        await Expect(RegisterPage.FormHeading).ToBeVisibleAsync();

        await RegisterPage.FillAsync("QA Duplicate", TestConfig.EmployeeEmail, "Sales", "Reg@12345!", "Reg@12345!");
        await Expect(RegisterPage.FullName).ToHaveValueAsync("QA Duplicate");
        await Expect(RegisterPage.Email).ToHaveValueAsync(TestConfig.EmployeeEmail);
        await Expect(RegisterPage.Password).ToHaveValueAsync("Reg@12345!");
        await Expect(RegisterPage.ConfirmPassword).ToHaveValueAsync("Reg@12345!");
        await RegisterPage.AssertDepartmentAsync("Sales");
        await RegisterPage.SubmitAsync();

        await Expect(RegisterPage.DuplicateEmailError).ToBeVisibleAsync();
        await Expect(RegisterPage.LogoutButton).ToBeHiddenAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/Account/Register"));
    }

    [Test]
    [Description("TC-03: Register with a 7-character password (one below the minimum).")]
    public async Task TC03_Register_WithSevenCharacterPassword_IsRejected()
    {
        var token = TestData.Token();
        var email = $"short.{token}@helpdesk.local";

        await RegisterPage.NavigateAsync();
        await Expect(RegisterPage.FormHeading).ToBeVisibleAsync();

        await RegisterPage.FillAsync("QA Short Password", email, "Sales", "Abc@123", "Abc@123");
        await Expect(RegisterPage.Email).ToHaveValueAsync(email);
        await Expect(RegisterPage.Password).ToHaveValueAsync("Abc@123");
        await Expect(RegisterPage.ConfirmPassword).ToHaveValueAsync("Abc@123");
        await RegisterPage.AssertDepartmentAsync("Sales");
        await RegisterPage.SubmitAsync();

        await Expect(RegisterPage.LengthError).ToBeVisibleAsync();
        await Expect(RegisterPage.LogoutButton).ToBeHiddenAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/Account/Register"));

        var login = await OpenLoginAttemptPageAsync(email, "Abcd@123");
        await Expect(new LoginPage(login).FailedLoginMessage).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-04: Register with a password that has no symbol.")]
    public async Task TC04_Register_WithPasswordMissingSymbol_IsRejected()
    {
        var token = TestData.Token();
        var email = $"weak.{token}@helpdesk.local";

        await RegisterPage.NavigateAsync();
        await Expect(RegisterPage.FormHeading).ToBeVisibleAsync();

        await RegisterPage.FillAsync("QA Weak Password", email, "Sales", "Password123", "Password123");
        await Expect(RegisterPage.Email).ToHaveValueAsync(email);
        await Expect(RegisterPage.Password).ToHaveValueAsync("Password123");
        await Expect(RegisterPage.ConfirmPassword).ToHaveValueAsync("Password123");
        await RegisterPage.AssertDepartmentAsync("Sales");
        await RegisterPage.SubmitAsync();

        await Expect(RegisterPage.SymbolError).ToBeVisibleAsync();
        await Expect(RegisterPage.LogoutButton).ToBeHiddenAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/Account/Register"));

        var login = await OpenLoginAttemptPageAsync(email, "Password123");
        await Expect(new LoginPage(login).FailedLoginMessage).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-05: Log in with valid credentials.")]
    public async Task TC05_Login_WithValidCredentials_ShowsEmployeeDashboard()
    {
        await LoginPage.NavigateAsync();
        await Expect(LoginPage.FormHeading).ToBeVisibleAsync();

        await LoginPage.LoginAsync(TestConfig.EmployeeEmail, TestConfig.DemoPassword);

        await Expect(LoginPage.LogoutButton).ToBeVisibleAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/Dashboard"));
        await Expect(DashboardPage.Title).ToContainTextAsync("Welcome back");
    }

    [Test]
    [Description("TC-06: Log in with a wrong password, and with an unknown email.")]
    public async Task TC06_Login_WithWrongPasswordOrUnknownEmail_ShowsSameGenericError()
    {
        var email = await RegisterNewEmployeeAsync(Page);
        await RegisterPage.LogoutAsync();

        await LoginPage.NavigateAsync();
        await LoginPage.LoginAsync(email, "Wrong@12345");
        await Expect(LoginPage.FailedLoginMessage).ToBeVisibleAsync();

        var token = TestData.Token();
        await LoginPage.FillAsync($"nobody.{token}@helpdesk.local", "Wrong@12345");
        await LoginPage.SubmitAsync();
        await Expect(LoginPage.FailedLoginMessage).ToBeVisibleAsync();

        await Expect(LoginPage.LogoutButton).ToBeHiddenAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/Account/Login"));
    }

    [Test]
    [Description("TC-07: Log in with a deactivated account.")]
    public async Task TC07_Login_WithInactiveAccount_IsRejected()
    {
        var email = UniqueEmail("inactive");
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);

        await CreateUserAsync(admin, email, "Employee", "Sales", $"QA Inactive {TestData.Token()}");
        await users.OpenEditAsync(email);
        await users.ActiveCheckbox.UncheckAsync();
        await users.SaveChangesAsync();
        await Expect(users.SuccessMessage).ToContainTextAsync("was updated");

        await users.OpenDetailsAsync(email);
        await Expect(users.Status).ToContainTextAsync("Inactive");

        var inactive = await OpenLoginAttemptPageAsync(email, TestConfig.TempPassword);
        var login = new LoginPage(inactive);
        await Expect(login.FailedLoginMessage).ToBeVisibleAsync();
        await Expect(login.LogoutButton).ToBeHiddenAsync();
        await Expect(inactive).ToHaveURLAsync(new Regex("/Account/Login"));
    }

    [Test]
    [Description("TC-08: Submit the login form with empty email and password.")]
    public async Task TC08_Login_WithEmptyForm_ShowsRequiredMessages()
    {
        await LoginPage.NavigateAsync();
        await Expect(LoginPage.FormHeading).ToBeVisibleAsync();

        await LoginPage.SubmitEmptyAsync();

        await Expect(LoginPage.EmailError).ToBeVisibleAsync();
        await Expect(LoginPage.PasswordError).ToBeVisibleAsync();
        await Expect(LoginPage.LogoutButton).ToBeHiddenAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/Account/Login"));
    }

    [Test]
    [Description("TC-09: Log in with the correct password after 5 failed attempts.")]
    public async Task TC09_Login_AfterFiveFailedAttempts_LocksAccount()
    {
        var email = await RegisterNewEmployeeAsync(Page);
        await RegisterPage.LogoutAsync();

        await LoginPage.NavigateAsync();
        for (var attempt = 1; attempt <= 5; attempt++)
        {
            await LoginPage.LoginAsync(email, "Wrong@12345");
            await Expect(LoginPage.LogoutButton).ToBeHiddenAsync();
        }

        await LoginPage.LoginAsync(email, TestConfig.NewUserPassword);

        await Expect(LoginPage.LockoutMessage).ToBeVisibleAsync();
        await Expect(LoginPage.LogoutButton).ToBeHiddenAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/Account/Login"));
    }

    [Test]
    [Description("TC-10: Open a protected page after logging out.")]
    public async Task TC10_Logout_EndsSession_AndProtectedPageRequiresLogin()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);

        await LoginPage.LogoutButton.ClickAsync();
        await Expect(LoginPage.LogoutButton).ToBeHiddenAsync();

        await TicketListPage.OpenMyTicketsAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("Account/Login"));
        await Expect(LoginPage.FormHeading).ToBeVisibleAsync();
    }
}
