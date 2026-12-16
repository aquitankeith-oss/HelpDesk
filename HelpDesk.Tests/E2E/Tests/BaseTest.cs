using System.Net.Http;
using Microsoft.Playwright.NUnit;

namespace HelpDesk.Tests.E2E.Tests;

/// <summary>Shared preparation for browser tests. The site must be running in isolated E2E mode.</summary>
public abstract class BaseTest : PageTest
{
    protected LoginPage LoginPage = null!;
    protected RegisterPage RegisterPage = null!;
    protected TicketCreatePage TicketCreatePage = null!;
    protected TicketDetailsPage TicketDetailsPage = null!;
    protected TicketListPage TicketListPage = null!;
    protected DashboardPage DashboardPage = null!;
    protected StaffTicketPage StaffTicketPage = null!;

    private readonly List<IBrowserContext> _extraContexts = new();

    public override BrowserNewContextOptions ContextOptions() =>
        new() { IgnoreHTTPSErrors = true };

    [OneTimeSetUp]
    public async Task EnsureSiteIsRunning()
    {
        using var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (_, _, _, _) => true
        };
        using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(10) };

        HttpResponseMessage response;
        try
        {
            response = await client.GetAsync(TestConfig.BaseUrl);
        }
        catch (Exception ex)
        {
            Assert.Fail($"Cannot reach the site at {TestConfig.BaseUrl}. Start it with the https-e2e profile " +
                        $"and make sure BASE_URL matches. Details: {ex.Message}");
            return;
        }

        using (response)
        {
            if (!response.Headers.TryGetValues("X-HelpDesk-E2E", out var values) ||
                !values.Contains("isolated", StringComparer.Ordinal))
            {
                Assert.Fail("E2E tests were stopped because the site is not running in isolated E2E mode. " +
                            "Start HelpDesk with the https-e2e launch profile. Do not run E2E tests against the normal database.");
            }
        }
    }

    // Base-class SetUp runs before any derived SetUp (see Segment 05 of the module).
    [SetUp]
    public void InitPages()
    {
        LoginPage = new LoginPage(Page);
        RegisterPage = new RegisterPage(Page);
        TicketCreatePage = new TicketCreatePage(Page);
        TicketDetailsPage = new TicketDetailsPage(Page);
        TicketListPage = new TicketListPage(Page);
        DashboardPage = new DashboardPage(Page);
        StaffTicketPage = new StaffTicketPage(Page);
    }

    [TearDown]
    public async Task CloseExtraContexts()
    {
        foreach (var context in _extraContexts) await context.CloseAsync();
        _extraContexts.Clear();
    }

    // ---------- extra windows (second user in the same test) ----------

    // A new tracked window. It is not logged in.
    protected async Task<IPage> NewWindowAsync()
    {
        var context = await Browser.NewContextAsync(new() { IgnoreHTTPSErrors = true });
        _extraContexts.Add(context);
        return await context.NewPageAsync();
    }

    // Logs in and proves it worked (Log out button appears).
    protected async Task<IPage> OpenLoggedInPageAsync(string email, string password = TestConfig.DemoPassword)
    {
        var page = await NewWindowAsync();
        var login = new LoginPage(page);
        await login.NavigateAndLoginAsync(email, password);
        await Expect(login.LogoutButton).ToBeVisibleAsync();
        return page;
    }

    // Logs in WITHOUT expecting success (for deactivated users, etc.). Replaces AdminTests.LoginPageAsAsync.
    protected async Task<IPage> OpenLoginAttemptPageAsync(string email, string password)
    {
        var page = await NewWindowAsync();
        await new LoginPage(page).NavigateAndLoginAsync(email, password);
        return page;
    }

    // ---------- logging in on the main Page ----------

    protected Task LoginAsync(string email, string password = TestConfig.DemoPassword) =>
        LoginPage.NavigateAndLoginAsync(email, password);

    protected static Task LoginAsync(IPage page, string email, string password = TestConfig.DemoPassword) =>
        new LoginPage(page).NavigateAndLoginAsync(email, password);

    protected async Task LoginAndWaitAsync(string email, string password = TestConfig.DemoPassword)
    {
        await LoginAsync(email, password);
        await Expect(LoginPage.LogoutButton).ToBeVisibleAsync();
    }

    // ---------- shared scenario preparation ----------

    protected static string UniqueTitle(string prefix) => TestData.UniqueTitle(prefix);

    protected static string UniqueEmail(string prefix) => TestData.UniqueEmail(prefix);

    protected static Task<int> SubmitTicketAsync(
        IPage page, string title, string category = "Hardware", string priority = "Medium") =>
        new TicketCreatePage(page).SubmitAsync(title, category, priority);

    protected async Task<string> RegisterNewEmployeeAsync(IPage page)
    {
        var register = new RegisterPage(page);
        var email = await register.RegisterNewAsync();

        await Assertions.Expect(page).ToHaveURLAsync(new Regex("/Account/Login"));
        var login = new LoginPage(page);
        await login.LoginAsync(email, TestConfig.NewUserPassword);
        await Assertions.Expect(login.LogoutButton).ToBeVisibleAsync();
        return email;
    }

    protected async Task<IPage> ClaimTicketAsTechAsync(int ticketId)
    {
        var tech = await OpenLoggedInPageAsync(TestConfig.TechnicianEmail);
        var staff = new StaffTicketPage(tech);
        await staff.NavigateAsync(ticketId);
        await staff.ClaimAsync();
        await Expect(staff.Status).ToHaveTextAsync("In Progress");
        return tech;
    }

    protected async Task ResolveTicketAsTechAsync(
        IPage tech, string description, string? rootCause = null, string? steps = null)
    {
        var staff = new StaffTicketPage(tech);
        await staff.ResolveAsync(description, rootCause, steps);
        await Expect(staff.Status).ToHaveTextAsync("Resolved");
    }

    // Creates a user through the real admin form (admin window must be logged in).
    protected async Task CreateUserAsync(
        IPage admin, string email, string role = "Employee",
        string department = "Sales", string? fullName = null)
    {
        var users = new AdminUsersPage(admin);
        await users.CreateAsync(email, role, department, fullName);
        await Expect(users.SuccessMessage).ToContainTextAsync("was created");
    }
}
