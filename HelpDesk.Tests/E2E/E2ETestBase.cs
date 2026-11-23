using System.Net.Http;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace HelpDesk.Tests.E2E;

/// <summary>Shared settings and helpers for browser tests. The site must be running.</summary>
public abstract class E2ETestBase : PageTest
{
    // CHANGE THIS ONE LINE to the https applicationUrl in HelpDesk > Properties > launchSettings.json
    protected const string BaseUrl = "https://localhost:7297";
    protected const string DemoPassword = "Demo@12345";

    public override BrowserNewContextOptions ContextOptions()
    {
        return new BrowserNewContextOptions { IgnoreHTTPSErrors = true };
    }

    // Runs once per test class. Fails with a clear message if the site cannot be reached.
    [OneTimeSetUp]
    public async Task EnsureSiteIsRunning()
    {
        using var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (_, _, _, _) => true
        };
        using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(10) };

        try
        {
            using var response = await client.GetAsync(BaseUrl);
        }
        catch (Exception ex)
        {
            Assert.Fail(
                $"Cannot reach the site at {BaseUrl}. Start it with Ctrl+F5 and make sure " +
                $"BaseUrl matches launchSettings.json. Details: {ex.Message}");
        }
    }

    protected async Task LoginAsync(string email, string password = DemoPassword)
    {
        await Page.GotoAsync($"{BaseUrl}/Account/Login");
        await Page.GetByLabel("Email Address", new() { Exact = true }).FillAsync(email);
        await Page.GetByLabel("Password", new() { Exact = true }).FillAsync(password);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Log in", Exact = true }).ClickAsync();
    }

    // Logs a specific page in (used when a test needs two different users at once).
    protected static async Task LoginAsync(IPage page, string email, string password = DemoPassword)
    {
        await page.GotoAsync($"{BaseUrl}/Account/Login");
        await page.GetByLabel("Email Address", new() { Exact = true }).FillAsync(email);
        await page.GetByLabel("Password", new() { Exact = true }).FillAsync(password);
        await page.GetByRole(AriaRole.Button, new() { Name = "Log in", Exact = true }).ClickAsync();
    }

    // Logs in and waits until the page proves it worked (the Log out button appears).
    protected async Task LoginAndWaitAsync(string email, string password = DemoPassword)
    {
        await LoginAsync(email, password);
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Log out" })).ToBeVisibleAsync();
    }
}