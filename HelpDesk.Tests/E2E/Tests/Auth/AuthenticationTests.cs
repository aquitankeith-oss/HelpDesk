namespace HelpDesk.Tests.E2E.Tests.Auth;

[TestFixture]
[Category("auth")]
public class AuthenticationTests : BaseTest
{
	// An unknown email is used on purpose: wrong passwords against a real demo
	// account would lock it out after 5 attempts and break other tests.
	[Test]
	[Description("TC-AUTH-01: an unknown email shows a generic error")]
	public async Task Login_WithUnknownEmail_ShowsGenericError()
	{
		await LoginAsync("nobody@helpdesk.local", "Wrong@12345");

		await Expect(Page.GetByText("Invalid email or password")).ToBeVisibleAsync();
	}

	[Test]
	[Description("TC-AUTH-02: an empty login form shows required-field messages")]
	public async Task Login_WithEmptyForm_ShowsRequiredFieldMessages()
	{
		await LoginPage.NavigateAsync();
		await LoginPage.SubmitEmptyAsync();

		await Expect(Page.GetByText("Email address is required.")).ToBeVisibleAsync();
		await Expect(Page.GetByText("Password is required.")).ToBeVisibleAsync();
	}

	[Test]
	[Description("TC-AUTH-03: logging in as an employee shows the Log out button")]
	public async Task Login_AsEmployee_ShowsLogoutButton()
	{
		await LoginAsync(TestConfig.EmployeeEmail);

		await Expect(LoginPage.LogoutButton).ToBeVisibleAsync();
	}

	[Test]
	[Description("TC-AUTH-04: an anonymous user is redirected to the login page")]
	public async Task AnonymousUser_IsRedirectedToLogin()
	{
		await TicketListPage.OpenMyTicketsAsync();

		await Expect(Page).ToHaveURLAsync(new Regex("Account/Login"));
		await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Log in to the Help Desk" })).ToBeVisibleAsync();
	}

	[Test]
	[Description("TC-AUTH-05: an employee cannot open the admin page")]
	public async Task Employee_CannotOpenAdminPage()
	{
		await LoginAndWaitAsync(TestConfig.EmployeeEmail);
		await Page.GotoAsync($"{TestConfig.BaseUrl}/AdminUsers");

		await Expect(Page).ToHaveURLAsync(new Regex("AccessDenied"));
		await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Access denied" })).ToBeVisibleAsync();
	}

	[Test]
	[Description("TC-AUTH-06: an administrator can open the admin page")]
	public async Task Administrator_CanOpenAdminPage()
	{
		await LoginAndWaitAsync(TestConfig.AdminEmail);
		await new AdminUsersPage(Page).NavigateAsync();

		await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Users", Exact = true })).ToBeVisibleAsync();
	}

	[Test]
	[Description("TC-AUTH-07: mismatched passwords on registration show an error")]
	public async Task Register_WithMismatchedPasswords_ShowsError()
	{
		await RegisterPage.NavigateAsync();
		await RegisterPage.FillPasswordsAsync("Demo@12345", "Different@123");
		await RegisterPage.SubmitAsync();

		await Expect(Page.GetByText("The passwords do not match.")).ToBeVisibleAsync();
	}
}