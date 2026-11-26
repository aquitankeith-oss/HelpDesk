using System.Net.Http;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using System.Text.RegularExpressions;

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

    // Browser contexts created by tests that need a second user. Disposed after each test.
    private readonly List<IBrowserContext> _extraContexts = new();

    [TearDown]
    public async Task CloseExtraContexts()
    {
        foreach (var context in _extraContexts)
        {
            await context.CloseAsync();
        }
        _extraContexts.Clear();
    }


    // Opens a separate, already logged-in browser window for another user.
    protected async Task<IPage> OpenLoggedInPageAsync(string email, string password = DemoPassword)
    {
        var context = await Browser.NewContextAsync(new() { IgnoreHTTPSErrors = true });
        _extraContexts.Add(context);

        var page = await context.NewPageAsync();
        await LoginAsync(page, email, password);
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Log out" })).ToBeVisibleAsync();
        return page;
    }

    protected static string UniqueTitle(string prefix) =>
        $"{prefix} {Guid.NewGuid().ToString("N")[..8]}";

    // Submits a ticket through the real form and returns its ID from the details URL.
    protected static async Task<int> SubmitTicketAsync(
        IPage page, string title, string category = "Hardware", string priority = "Medium")
    {
        await page.GotoAsync($"{BaseUrl}/Tickets/Create");
        await page.GetByLabel("Title", new() { Exact = true }).FillAsync(title);
        await page.GetByLabel("Category", new() { Exact = true })
            .SelectOptionAsync(new SelectOptionValue { Label = category });
        await page.GetByLabel("Priority", new() { Exact = true })
            .SelectOptionAsync(new SelectOptionValue { Label = priority });
        await page.GetByLabel("Describe the problem")
            .FillAsync("Automated test: the device does not respond as expected.");
        await page.GetByRole(AriaRole.Button, new() { Name = "Submit ticket" }).ClickAsync();

        await page.WaitForURLAsync(new Regex(@"/Tickets/Details/\d+"));
        return int.Parse(Regex.Match(page.Url, @"/Tickets/Details/(\d+)").Groups[1].Value);
    }

    // Registers a brand-new employee through the real form. The page ends up signed in.
    protected static async Task<string> RegisterNewEmployeeAsync(IPage page)
    {
        var email = $"emp.{Guid.NewGuid().ToString("N")[..8]}@helpdesk.local";

        await page.GotoAsync($"{BaseUrl}/Account/Register");
        await page.GetByLabel("Full Name").FillAsync("Dashboard Tester");
        await page.GetByLabel("Email Address").FillAsync(email);
        await page.GetByLabel("Department", new() { Exact = true })
            .SelectOptionAsync(new SelectOptionValue { Label = "Sales" });
        await page.GetByLabel("Password", new() { Exact = true }).FillAsync("Reg@12345!");
        await page.GetByLabel("Confirm Password").FillAsync("Reg@12345!");
        await page.GetByRole(AriaRole.Button, new() { Name = "Create account" }).ClickAsync();
        await Assertions.Expect(page.GetByRole(AriaRole.Button, new() { Name = "Log out" })).ToBeVisibleAsync();

        return email;
    }

    // Opens a technician window, claims the ticket, and returns that window.
    protected async Task<IPage> ClaimTicketAsTechAsync(int ticketId)
    {
        var tech = await OpenLoggedInPageAsync("tech1@helpdesk.local");
        await tech.GotoAsync($"{BaseUrl}/Staff/Details/{ticketId}");
        await tech.GetByRole(AriaRole.Button, new() { Name = "Claim this ticket" }).ClickAsync();
        await Expect(tech.Locator("#ticket-status")).ToHaveTextAsync("In Progress");
        return tech;
    }

    // Resolves the ticket that the technician's page currently shows.
    // Resolves the ticket that the technician's page currently shows (steps, optional root cause, description).
    protected async Task ResolveTicketAsTechAsync(
        IPage tech, string description, string? rootCause = null, string? steps = null)
    {
        await tech.GetByLabel("Troubleshooting steps taken")
            .FillAsync(steps ?? "Checked the device, the logs, and the configuration.");
        if (rootCause is not null)
        {
            await tech.GetByLabel("Root cause (if known)").FillAsync(rootCause);
        }
        await tech.GetByLabel("Resolution description").FillAsync(description);
        await tech.GetByRole(AriaRole.Button, new() { Name = "Resolve ticket" }).ClickAsync();
        await Expect(tech.Locator("#ticket-status")).ToHaveTextAsync("Resolved");
    }
}