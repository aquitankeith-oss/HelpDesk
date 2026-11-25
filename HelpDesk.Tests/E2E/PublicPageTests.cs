using Microsoft.Playwright;
using NUnit.Framework;

namespace HelpDesk.Tests.E2E;

[TestFixture]
public class PublicPageTests : E2ETestBase
{
    // TC-PUB-01: About page is public
    [Test]
    public async Task AboutPage_IsVisibleWithoutLogin()
    {
        await Page.GotoAsync($"{BaseUrl}/Home/About");

        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "About the IT Help Desk" })).ToBeVisibleAsync();
    }

    // TC-PUB-02: contact form validation
    [Test]
    public async Task ContactForm_WithEmptyFields_ShowsValidationMessages()
    {
        await Page.GotoAsync($"{BaseUrl}/Contact");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Send message" }).ClickAsync();

        await Expect(Page.GetByText("Please enter your name.")).ToBeVisibleAsync();
        await Expect(Page.GetByText("Please enter your email address.")).ToBeVisibleAsync();
        await Expect(Page.GetByText("Please enter a subject.")).ToBeVisibleAsync();
        await Expect(Page.GetByText("Please enter a message.")).ToBeVisibleAsync();
    }

    // TC-PUB-03: invalid email format is rejected
    [Test]
    public async Task ContactForm_WithInvalidEmail_ShowsFormatMessage()
    {
        await Page.GotoAsync($"{BaseUrl}/Contact");
        await Page.GetByLabel("Your Name").FillAsync("Test Visitor");
        await Page.GetByLabel("Email Address").FillAsync("not-an-email");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Send message" }).ClickAsync();

        await Expect(Page.GetByText("Please enter a valid email address.")).ToBeVisibleAsync();
    }

    // TC-PUB-04: a visitor's message reaches the administrator
    [Test]
    public async Task ContactMessage_IsVisibleToAdministrator()
    {
        var subject = UniqueTitle("Hello");

        await Page.GotoAsync($"{BaseUrl}/Contact");
        await Page.GetByLabel("Your Name").FillAsync("Test Visitor");
        await Page.GetByLabel("Email Address").FillAsync("visitor@example.com");
        await Page.GetByLabel("Subject", new() { Exact = true }).FillAsync(subject);
        await Page.GetByLabel("Message", new() { Exact = true }).FillAsync("This is an automated test message.");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Send message" }).ClickAsync();
        await Expect(Page.Locator("#status-success")).ToContainTextAsync("Thank you");

        var admin = await OpenLoggedInPageAsync("admin@helpdesk.local");
        await admin.GotoAsync($"{BaseUrl}/AdminMessages");
        await Expect(admin.Locator("body")).ToContainTextAsync(subject);
    }
}