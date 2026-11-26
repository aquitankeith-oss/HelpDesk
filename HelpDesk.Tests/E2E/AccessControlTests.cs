using System.Text.RegularExpressions;
using Microsoft.Playwright;
using NUnit.Framework;

namespace HelpDesk.Tests.E2E;

[TestFixture]
public class AccessControlTests : E2ETestBase
{
    private const string Anonymous = "anonymous";
    private const string Employee = "employee";
    private const string Technician = "technician";
    private const string Administrator = "administrator";

    private static readonly string[] AllUsers = { Employee, Technician, Administrator };
    private static readonly string[] StaffOnly = { Technician, Administrator };
    private static readonly string[] AdminOnly = { Administrator }; 

    private static readonly string[] TechnicianOnly = { Technician };

    // Every protected area and the roles that may open it
    private static readonly (string Path, string[] Allowed)[] Routes =
    {
        ("/Tickets", AllUsers),
        ("/Dashboard", AllUsers),
        ("/Tickets/Create", AllUsers),
        ("/Account/Profile", AllUsers),
        ("/Account/ChangePassword", AllUsers),
        ("/Staff", StaffOnly),
        ("/AdminUsers", AdminOnly),
        ("/AdminUsers/Create", AdminOnly),
        ("/AdminCategories", AdminOnly),
        ("/AdminMessages", AdminOnly),
        ("/AdminTickets/Deleted", AdminOnly)
    };

    private static string EmailFor(string who) => who switch
    {
        Employee => "emp1@helpdesk.local",
        Technician => "tech1@helpdesk.local",
        Administrator => "admin@helpdesk.local",
        _ => throw new ArgumentOutOfRangeException(nameof(who))
    };

    public static IEnumerable<TestCaseData> AccessMatrix()
    {
        foreach (var (path, allowed) in Routes)
        {
            foreach (var who in new[] { Anonymous, Employee, Technician, Administrator })
            {
                var expected = allowed.Contains(who) ? "ok" : who == Anonymous ? "login" : "denied";
                yield return new TestCaseData(path, who, expected)
                    .SetName($"TC-AUTHZ-01 {who} opening {path} gives {expected}");
            }
        }
    }

    // TC-AUTHZ-01: every role against every protected page
    [TestCaseSource(nameof(AccessMatrix))]
    public async Task Route_EnforcesRoleAccess(string path, string who, string expected)
    {
        if (who != Anonymous)
        {
            await LoginAndWaitAsync(EmailFor(who));
        }

        var response = await Page.GotoAsync($"{BaseUrl}{path}");

        switch (expected)
        {
            case "ok":
                Assert.That(response!.Status, Is.EqualTo(200));
                await Expect(Page).Not.ToHaveURLAsync(new Regex("Account/(Login|AccessDenied)"));
                break;
            case "login":
                await Expect(Page).ToHaveURLAsync(new Regex("Account/Login"));
                break;
            case "denied":
                await Expect(Page).ToHaveURLAsync(new Regex("Account/AccessDenied"));
                break;
        }
    }

    // TC-AUTHZ-02: a forged POST without an anti-forgery token is rejected and changes nothing
    [Test]
    public async Task Post_WithoutAntiForgeryToken_IsRejected()
    {
        await LoginAndWaitAsync("emp1@helpdesk.local");
        var id = await SubmitTicketAsync(Page, UniqueTitle("Csrf"));

        var response = await Page.Context.APIRequest.PostAsync(
            $"{BaseUrl}/Tickets/Cancel/{id}", new() { IgnoreHTTPSErrors = true });

        Assert.That(response.Status, Is.EqualTo(400));

        await Page.GotoAsync($"{BaseUrl}/Tickets/Details/{id}");
        await Expect(Page.Locator("#ticket-status")).ToHaveTextAsync("New");
    }

    // TC-AUTHZ-03: extra posted fields cannot turn a self-registered user into an administrator
    [Test]
    public async Task Registration_CannotGrantPrivilegedRoles()
    {
        var email = $"sneaky.{Guid.NewGuid().ToString("N")[..8]}@helpdesk.local";

        await Page.GotoAsync($"{BaseUrl}/Account/Register");
        await Page.GetByLabel("Full Name").FillAsync("Sneaky Tester");
        await Page.GetByLabel("Email Address").FillAsync(email);
        await Page.GetByLabel("Department", new() { Exact = true })
            .SelectOptionAsync(new SelectOptionValue { Label = "Sales" });
        await Page.GetByLabel("Password", new() { Exact = true }).FillAsync("Reg@12345!");
        await Page.GetByLabel("Confirm Password").FillAsync("Reg@12345!");

        // Simulate an attacker adding role fields the form does not offer.
        await Page.EvaluateAsync(@"() => {
            const form = document.querySelector('main form');
            for (const name of ['SelectedRoles', 'Role', 'Roles', 'IsAdmin']) {
                const input = document.createElement('input');
                input.type = 'hidden';
                input.name = name;
                input.value = name === 'IsAdmin' ? 'true' : 'Administrator';
                form.appendChild(input);
            }
        }");

        await Page.GetByRole(AriaRole.Button, new() { Name = "Create account" }).ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Log out" })).ToBeVisibleAsync();

        await Expect(Page.Locator(".navbar .badge")).ToHaveTextAsync("Employee");

        await Page.GotoAsync($"{BaseUrl}/AdminUsers");
        await Expect(Page).ToHaveURLAsync(new Regex("AccessDenied"));
    }

    // TC-AUTHZ-04: the login page never redirects to another website
    [Test]
    public async Task Login_IgnoresExternalReturnUrl()
    {
        var evil = Uri.EscapeDataString("https://evil.example.com/");
        await Page.GotoAsync($"{BaseUrl}/Account/Login?returnUrl={evil}");
        await Page.GetByLabel("Email Address", new() { Exact = true }).FillAsync("emp1@helpdesk.local");
        await Page.GetByLabel("Password", new() { Exact = true }).FillAsync(DemoPassword);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Log in", Exact = true }).ClickAsync();

        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Log out" })).ToBeVisibleAsync();
        Assert.That(Page.Url, Does.StartWith(BaseUrl));
    }

    // TC-AUTHZ-05: login errors do not reveal whether an account exists
    [Test]
    public async Task LoginError_IsIdenticalForUnknownEmailAndWrongPassword()
    {
        var unknownEmail = await FailedLoginMessageAsync("nobody.here@helpdesk.local", "Wrong@12345");
        var wrongPassword = await FailedLoginMessageAsync("emp1@helpdesk.local", "Wrong@12345");

        Assert.That(unknownEmail, Is.Not.Empty);
        Assert.That(unknownEmail, Is.EqualTo(wrongPassword));
    }

    private async Task<string> FailedLoginMessageAsync(string email, string password)
    {
        await Page.GotoAsync($"{BaseUrl}/Account/Login");
        await Page.GetByLabel("Email Address", new() { Exact = true }).FillAsync(email);
        await Page.GetByLabel("Password", new() { Exact = true }).FillAsync(password);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Log in", Exact = true }).ClickAsync();

        var summary = Page.Locator(".validation-summary-errors");
        await Expect(summary).ToBeVisibleAsync();
        return (await summary.InnerTextAsync()).Trim();
    }
}