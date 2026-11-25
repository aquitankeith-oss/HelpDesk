using Microsoft.Playwright;
using NUnit.Framework;

namespace HelpDesk.Tests.E2E;

[TestFixture]
public class ProfileTests : E2ETestBase
{
    private const string StartPassword = "Reg@12345!";

    // Registers a brand-new employee through the real form (signs them in) and returns the email.
    private async Task<string> RegisterFreshUserAsync(IPage page)
    {
        var email = $"prof.{Guid.NewGuid().ToString("N")[..8]}@helpdesk.local";

        await page.GotoAsync($"{BaseUrl}/Account/Register");
        await page.GetByLabel("Full Name").FillAsync("Profile Tester");
        await page.GetByLabel("Email Address").FillAsync(email);
        await page.GetByLabel("Department", new() { Exact = true })
            .SelectOptionAsync(new SelectOptionValue { Label = "Sales" });
        await page.GetByLabel("Password", new() { Exact = true }).FillAsync(StartPassword);
        await page.GetByLabel("Confirm Password").FillAsync(StartPassword);
        await page.GetByRole(AriaRole.Button, new() { Name = "Create account" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Log out" })).ToBeVisibleAsync();

        return email;
    }

    // TC-UI-01: password show/hide toggle
    [Test]
    public async Task LoginPage_PasswordToggle_ShowsAndHidesPassword()
    {
        await Page.GotoAsync($"{BaseUrl}/Account/Login");
        var password = Page.GetByLabel("Password", new() { Exact = true });
        await password.FillAsync("Secret@123");

        await Expect(password).ToHaveAttributeAsync("type", "password");

        await Page.GetByRole(AriaRole.Button, new() { Name = "Show password" }).ClickAsync();
        await Expect(password).ToHaveAttributeAsync("type", "text");

        await Page.GetByRole(AriaRole.Button, new() { Name = "Hide password" }).ClickAsync();
        await Expect(password).ToHaveAttributeAsync("type", "password");
    }

    // TC-PROF-01: a user can update their own profile
    [Test]
    public async Task User_CanUpdateOwnProfile()
    {
        var email = await RegisterFreshUserAsync(Page);

        await Page.GotoAsync($"{BaseUrl}/Account/Profile");
        await Expect(Page.Locator("#profile-email")).ToHaveTextAsync(email);

        await Page.GetByLabel("Full Name").FillAsync("Renamed Tester");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Save changes" }).ClickAsync();

        await Expect(Page.Locator("#status-success")).ToContainTextAsync("profile was updated");
        await Expect(Page.GetByLabel("Full Name")).ToHaveValueAsync("Renamed Tester");
    }

    // TC-PROF-02: profile form validation
    [Test]
    public async Task Profile_WithEmptyName_ShowsValidationMessage()
    {
        await RegisterFreshUserAsync(Page);

        await Page.GotoAsync($"{BaseUrl}/Account/Profile");
        await Page.GetByLabel("Full Name").FillAsync("");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Save changes" }).ClickAsync();

        await Expect(Page.GetByText("Full name is required.")).ToBeVisibleAsync();
    }

    // TC-PROF-03: wrong current password is rejected
    [Test]
    public async Task ChangePassword_WithWrongCurrentPassword_ShowsError()
    {
        await RegisterFreshUserAsync(Page);

        await Page.GotoAsync($"{BaseUrl}/Account/ChangePassword");
        await Page.GetByLabel("Current Password", new() { Exact = true }).FillAsync("Not@TheRight1");
        await Page.GetByLabel("New Password", new() { Exact = true }).FillAsync("Better@67890");
        await Page.GetByLabel("Confirm New Password").FillAsync("Better@67890");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Change password" }).ClickAsync();

        await Expect(Page.GetByText("The current password is incorrect.")).ToBeVisibleAsync();
    }

    // TC-PROF-04: password change works, keeps the user signed in, and the new password logs in
    [Test]
    public async Task ChangePassword_WithValidDetails_UpdatesPassword()
    {
        const string newPassword = "Better@67890";
        var email = await RegisterFreshUserAsync(Page);

        await Page.GotoAsync($"{BaseUrl}/Account/ChangePassword");
        await Page.GetByLabel("Current Password", new() { Exact = true }).FillAsync(StartPassword);
        await Page.GetByLabel("New Password", new() { Exact = true }).FillAsync(newPassword);
        await Page.GetByLabel("Confirm New Password").FillAsync(newPassword);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Change password" }).ClickAsync();

        await Expect(Page.Locator("#status-success")).ToContainTextAsync("password was changed");
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Log out" })).ToBeVisibleAsync();

        var context = await Browser.NewContextAsync(new() { IgnoreHTTPSErrors = true });
        var other = await context.NewPageAsync();
        await LoginAsync(other, email, newPassword);
        await Expect(other.GetByRole(AriaRole.Button, new() { Name = "Log out" })).ToBeVisibleAsync();
        await context.CloseAsync();
    }
}