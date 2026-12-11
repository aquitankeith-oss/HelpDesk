namespace HelpDesk.Tests.E2E.Tests.TestPlan;

[TestFixture]
[Category("F-01")]
public class F01_AuthenticationTests : BaseTest
{
    [Test]
    [Description("TC-01: Register with valid details and redirect to login.")]
    public async Task TC01_Register_WithValidDetails_CreatesEmployeeAndSignsIn()
    {
        var token = TestData.Token();
        var fullName = $"QA Tester {token}";
        var email = $"reg.{token}@helpdesk.local";

        await RegisterPage.NavigateAsync();
        await RegisterPage.FillAsync(fullName, email, "Sales", "Abcd@123", "Abcd@123");
        await RegisterPage.SubmitAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("/Account/Login"));
        await Expect(RegisterPage.LogoutButton).ToBeHiddenAsync();
        await Expect(Page.Locator("#status-success")).ToContainTextAsync("Your account was created successfully. Please log in.");

        await LoginPage.LoginAsync(email, "Abcd@123");
        await Expect(LoginPage.LogoutButton).ToBeVisibleAsync();

        var profile = new ProfilePage(Page);
        await profile.NavigateAsync();
        await profile.AssertProfileAsync(fullName, email, "Sales");
    }

    [Test]
    [Description("TC-02: Log in with valid employee credentials.")]
    public async Task TC02_Login_WithValidCredentials_ShowsEmployeeDashboard()
    {
        await LoginPage.NavigateAsync();
        await LoginPage.LoginAsync(TestConfig.EmployeeEmail, TestConfig.DemoPassword);

        await Expect(LoginPage.LogoutButton).ToBeVisibleAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/Dashboard"));
        await Expect(DashboardPage.Title).ToContainTextAsync("Welcome back");
    }

    [Test]
    [Description("TC-03: Reject wrong password and unknown email with the same error.")]
    public async Task TC03_Login_WithInvalidCredentials_ShowsGenericError()
    {
        var email = await RegisterNewEmployeeAsync(Page);
        await RegisterPage.LogoutAsync();

        await LoginPage.NavigateAsync();
        await LoginPage.LoginAsync(email, "Wrong@12345");
        await Expect(LoginPage.FailedLoginMessage).ToBeVisibleAsync();

        await LoginPage.FillAsync($"nobody.{TestData.Token()}@helpdesk.local", "Wrong@12345");
        await LoginPage.SubmitAsync();
        await Expect(LoginPage.FailedLoginMessage).ToBeVisibleAsync();
        await Expect(LoginPage.LogoutButton).ToBeHiddenAsync();
    }

    [Test]
    [Description("TC-04: Log out and require login for a protected page.")]
    public async Task TC04_Logout_EndsSession_AndProtectedPageRequiresLogin()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await LoginPage.LogoutButton.ClickAsync();
        await Expect(LoginPage.LogoutButton).ToBeHiddenAsync();

        await TicketListPage.OpenMyTicketsAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("Account/Login"));
        await Expect(LoginPage.FormHeading).ToBeVisibleAsync();
    }
}
