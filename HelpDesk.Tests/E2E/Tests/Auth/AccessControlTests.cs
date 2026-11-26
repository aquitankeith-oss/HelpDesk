using System.Text.RegularExpressions;
using Microsoft.Playwright;
using NUnit.Framework;

namespace HelpDesk.Tests.E2E.Tests.Auth;

[TestFixture]
[Category("auth")]
public class AccessControlTests  : BaseTest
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
        Employee => TestConfig.EmployeeEmail,
        Technician => TestConfig.TechnicianEmail,
        Administrator => TestConfig.AdminEmail,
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

        var response = await Page.GotoAsync($"{TestConfig.BaseUrl}{path}");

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

    [Test]
    [Description("TC-AUTHZ-02: a forged POST without an anti-forgery token is rejected and changes nothing")]
    public async Task Post_WithoutAntiForgeryToken_IsRejected()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("Csrf"));

        var response = await Page.Context.APIRequest.PostAsync(
            $"{TestConfig.BaseUrl}/Tickets/Cancel/{id}", new() { IgnoreHTTPSErrors = true });

        Assert.That(response.Status, Is.EqualTo(400));

        await TicketDetailsPage.NavigateAsync(id);
        await Expect(TicketDetailsPage.Status).ToHaveTextAsync("New");
    }

    [Test]
    [Description("TC-AUTHZ-03: extra posted fields cannot turn a self-registered user into an administrator")]
    public async Task Registration_CannotGrantPrivilegedRoles()
    {
        var email = TestData.UniqueEmail("sneaky");

        await RegisterPage.NavigateAsync();
        await RegisterPage.FillAsync("Sneaky Tester", email, "Sales",
            TestConfig.NewUserPassword, TestConfig.NewUserPassword);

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

        await RegisterPage.SubmitAsync();
        await Expect(RegisterPage.LogoutButton).ToBeVisibleAsync();

        await Expect(Page.Locator(".navbar .badge")).ToHaveTextAsync("Employee");

        await new AdminUsersPage(Page).NavigateAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("AccessDenied"));
    }

    [Test]
    [Description("TC-AUTHZ-04: the login page never redirects to another website")]
    public async Task Login_IgnoresExternalReturnUrl()
    {
        await LoginPage.NavigateAsync("https://evil.example.com/");
        await LoginPage.LoginAsync(TestConfig.EmployeeEmail);

        await Expect(LoginPage.LogoutButton).ToBeVisibleAsync();
        Assert.That(Page.Url, Does.StartWith(TestConfig.BaseUrl));
    }

    [Test]
    [Description("TC-AUTHZ-05: login errors do not reveal whether an account exists")]
    public async Task LoginError_IsIdenticalForUnknownEmailAndWrongPassword()
    {
        var unknownEmail = await LoginPage.GetFailedLoginMessageAsync("nobody.here@helpdesk.local", "Wrong@12345");
        var wrongPassword = await LoginPage.GetFailedLoginMessageAsync(TestConfig.EmployeeEmail, "Wrong@12345");

        Assert.That(unknownEmail, Is.Not.Empty);
        Assert.That(unknownEmail, Is.EqualTo(wrongPassword));
    }

}