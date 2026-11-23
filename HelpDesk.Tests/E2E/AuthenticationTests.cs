using System.Text.RegularExpressions;
using Microsoft.Playwright;
using NUnit.Framework;

namespace HelpDesk.Tests.E2E;

[TestFixture]
public class AuthenticationTests : E2ETestBase
{
    // TC-AUTH-01. An unknown email is used on purpose: wrong passwords against a real
    // demo account would lock it out after 5 attempts and break other tests.
    [Test]
    public async Task Login_WithUnknownEmail_ShowsGenericError()
    {
        await LoginAsync("nobody@helpdesk.local", "Wrong@12345");

        await Expect(Page.GetByText("Invalid email or password")).ToBeVisibleAsync();
    }

    // TC-AUTH-02. Form validation
    [Test]
    public async Task Login_WithEmptyForm_ShowsRequiredFieldMessages()
    {
        await Page.GotoAsync($"{BaseUrl}/Account/Login");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Log in", Exact = true }).ClickAsync();

        await Expect(Page.GetByText("Email address is required.")).ToBeVisibleAsync();
        await Expect(Page.GetByText("Password is required.")).ToBeVisibleAsync();
    }

    // TC-AUTH-03
    [Test]
    public async Task Login_AsEmployee_ShowsLogoutButton()
    {
        await LoginAsync("emp1@helpdesk.local");

        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Log out" })).ToBeVisibleAsync();
    }

    // TC-AUTH-04
    [Test]
    public async Task AnonymousUser_IsRedirectedToLogin()
    {
        await Page.GotoAsync($"{BaseUrl}/AccessCheck/Any");

        await Expect(Page).ToHaveURLAsync(new Regex("Account/Login"));
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Log in to the Help Desk" })).ToBeVisibleAsync();
    }

    // TC-AUTH-05
    [Test]
    public async Task Employee_CannotOpenAdminPage()
    {
        await LoginAndWaitAsync("emp1@helpdesk.local");
        await Page.GotoAsync($"{BaseUrl}/AccessCheck/Admin");

        await Expect(Page).ToHaveURLAsync(new Regex("AccessDenied"));
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Access denied" })).ToBeVisibleAsync();
    }

    // TC-AUTH-06
    [Test]
    public async Task Administrator_CanOpenAdminPage()
    {
        await LoginAndWaitAsync("admin@helpdesk.local");
        await Page.GotoAsync($"{BaseUrl}/AccessCheck/Admin");

        await Expect(Page.Locator("body")).ToContainTextAsync("Access granted (administrator): admin@helpdesk.local");
    }

    // TC-AUTH-07. Form validation on the registration page
    [Test]
    public async Task Register_WithMismatchedPasswords_ShowsError()
    {
        await Page.GotoAsync($"{BaseUrl}/Account/Register");
        await Page.GetByLabel("Password", new() { Exact = true }).FillAsync("Demo@12345");
        await Page.GetByLabel("Confirm Password").FillAsync("Different@123");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Create account" }).ClickAsync();

        await Expect(Page.GetByText("The passwords do not match.")).ToBeVisibleAsync();
    }
}