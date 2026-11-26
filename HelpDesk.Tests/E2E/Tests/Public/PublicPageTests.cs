using Microsoft.Playwright;
using NUnit.Framework;

namespace HelpDesk.Tests.E2E.Tests.Public;

[TestFixture]
[Category("public")]
public class PublicPageTests  : BaseTest
{
    [Test]
    [Description("TC-PUB-01: About page is public")]

    public async Task AboutPage_IsVisibleWithoutLogin()
    {
        await Page.GotoAsync($"{TestConfig.BaseUrl}/Home/About");

        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "About the IT Help Desk" })).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-PUB-02: contact form validation")]
    public async Task ContactForm_WithEmptyFields_ShowsValidationMessages()
    {
        await Page.GotoAsync($"{TestConfig.BaseUrl}/Contact");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Send message" }).ClickAsync();

        await Expect(Page.GetByText("Please enter your name.")).ToBeVisibleAsync();
        await Expect(Page.GetByText("Please enter your email address.")).ToBeVisibleAsync();
        await Expect(Page.GetByText("Please enter a subject.")).ToBeVisibleAsync();
        await Expect(Page.GetByText("Please enter a message.")).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-PUB-03: invalid email format is rejected")]
    public async Task ContactForm_WithInvalidEmail_ShowsFormatMessage()
    {
        await Page.GotoAsync($"{TestConfig.BaseUrl}/Contact");
        await Page.GetByLabel("Your Name").FillAsync("Test Visitor");
        await Page.GetByLabel("Email Address").FillAsync("not-an-email");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Send message" }).ClickAsync();

        await Expect(Page.GetByText("Please enter a valid email address.")).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-PUB-04: a visitor's message reaches the administrator")]
    public async Task ContactMessage_IsVisibleToAdministrator()
    {
        var subject = UniqueTitle("Hello");

        await Page.GotoAsync($"{TestConfig.BaseUrl}/Contact");
        await Page.GetByLabel("Your Name").FillAsync("Test Visitor");
        await Page.GetByLabel("Email Address").FillAsync("visitor@example.com");
        await Page.GetByLabel("Subject", new() { Exact = true }).FillAsync(subject);
        await Page.GetByLabel("Message", new() { Exact = true }).FillAsync("This is an automated test message.");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Send message" }).ClickAsync();
        await Expect(Page.Locator("#status-success")).ToContainTextAsync("Thank you");

        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await admin.GotoAsync($"{TestConfig.BaseUrl}/AdminMessages");
        await Expect(admin.Locator("body")).ToContainTextAsync(subject);
    }
}