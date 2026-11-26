using Microsoft.Playwright;
using NUnit.Framework;

namespace HelpDesk.Tests.E2E.Tests.Auth;

[TestFixture]
[Category("auth")]
public class ProfileTests  : BaseTest
{
	// Registers a brand-new employee through the real form (signs them in) and returns the email.
	private async Task<string> RegisterFreshUserAsync()
	{
		var email = await RegisterPage.RegisterNewAsync("Profile Tester", "prof");
		await Expect(RegisterPage.LogoutButton).ToBeVisibleAsync();
		return email;
	}

	[Test]
    [Description("TC-UI-01: password show/hide toggle")]
    public async Task LoginPage_PasswordToggle_ShowsAndHidesPassword()
    {
		await LoginPage.NavigateAsync();
		var password = LoginPage.PasswordField;
		await password.FillAsync("Secret@123");

		await Expect(password).ToHaveAttributeAsync("type", "password");

		await LoginPage.ShowPasswordButton.ClickAsync();
		await Expect(password).ToHaveAttributeAsync("type", "text");

		await LoginPage.HidePasswordButton.ClickAsync();
		await Expect(password).ToHaveAttributeAsync("type", "password");
	}

    [Test]
    [Description("TC-PROF-01: a user can update their own profile")]
    public async Task User_CanUpdateOwnProfile()
    {
        var email = await RegisterFreshUserAsync();

        await Page.GotoAsync($"{TestConfig.BaseUrl}/Account/Profile");
        await Expect(Page.Locator("#profile-email")).ToHaveTextAsync(email);

        await Page.GetByLabel("Full Name").FillAsync("Renamed Tester");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Save changes" }).ClickAsync();

        await Expect(Page.Locator("#status-success")).ToContainTextAsync("profile was updated");
        await Expect(Page.GetByLabel("Full Name")).ToHaveValueAsync("Renamed Tester");
    }

    [Test]
    [Description("TC-PROF-02: profile form validation")]
    public async Task Profile_WithEmptyName_ShowsValidationMessage()
    {
        await RegisterFreshUserAsync();

        await Page.GotoAsync($"{TestConfig.BaseUrl}/Account/Profile");
        await Page.GetByLabel("Full Name").FillAsync("");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Save changes" }).ClickAsync();

        await Expect(Page.GetByText("Full name is required.")).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-PROF-03: wrong current password is rejected")]
    public async Task ChangePassword_WithWrongCurrentPassword_ShowsError()
    {
        await RegisterFreshUserAsync();

        await Page.GotoAsync($"{TestConfig.BaseUrl}/Account/ChangePassword");
        await Page.GetByLabel("Current Password", new() { Exact = true }).FillAsync("Not@TheRight1");
        await Page.GetByLabel("New Password", new() { Exact = true }).FillAsync("Better@67890");
        await Page.GetByLabel("Confirm New Password").FillAsync("Better@67890");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Change password" }).ClickAsync();

        await Expect(Page.GetByText("The current password is incorrect.")).ToBeVisibleAsync();
    }

	[Test]
	[Description("TC-PROF-04: password change works, keeps the user signed in, and the new password logs in")]
	public async Task ChangePassword_WithValidDetails_UpdatesPassword()
	{
		const string newPassword = "Better@67890";
		var email = await RegisterFreshUserAsync();

		await Page.GotoAsync($"{TestConfig.BaseUrl}/Account/ChangePassword");
		await Page.GetByLabel("Current Password", new() { Exact = true }).FillAsync(TestConfig.NewUserPassword);
		await Page.GetByLabel("New Password", new() { Exact = true }).FillAsync(newPassword);
		await Page.GetByLabel("Confirm New Password").FillAsync(newPassword);
		await Page.GetByRole(AriaRole.Button, new() { Name = "Change password" }).ClickAsync();

		await Expect(Page.Locator("#status-success")).ToContainTextAsync("password was changed");
		await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Log out" })).ToBeVisibleAsync();

		// Logs in with the new password in a separate window and asserts the Log out button appears.
		await OpenLoggedInPageAsync(email, newPassword);
	}
}