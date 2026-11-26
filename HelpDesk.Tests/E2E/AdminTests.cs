using System.Text.RegularExpressions;
using Microsoft.Playwright;
using NUnit.Framework;

namespace HelpDesk.Tests.E2E;

[TestFixture]
public class AdminTests : E2ETestBase
{
    private const string TempPassword = "Temp@12345";

    private static string UniqueEmail(string prefix) =>
        $"{prefix}.{Guid.NewGuid().ToString("N")[..8]}@helpdesk.local";

    // Creates a user through the real admin form. The admin page must already be logged in.
    private async Task CreateUserAsync(IPage admin, string email, string role, string department = "Sales")
    {
        await admin.GotoAsync($"{BaseUrl}/AdminUsers/Create");
        await admin.GetByLabel("Full Name").FillAsync("QA " + email[..8]);
        await admin.GetByLabel("Email Address").FillAsync(email);
        await admin.GetByLabel("Department", new() { Exact = true })
            .SelectOptionAsync(new SelectOptionValue { Label = department });
        await admin.GetByLabel("Temporary Password").FillAsync(TempPassword);
        await admin.GetByLabel("Confirm Password").FillAsync(TempPassword);

        // Employee is ticked by default. Adjust to the requested role.
        if (role != "Employee")
        {
            await admin.GetByLabel("Employee", new() { Exact = true }).UncheckAsync();
            await admin.GetByLabel(role, new() { Exact = true }).CheckAsync();
        }

        await admin.GetByRole(AriaRole.Button, new() { Name = "Create user" }).ClickAsync();
        await Expect(admin.Locator("#status-success")).ToContainTextAsync("was created");
    }

    private static ILocator UserRow(IPage admin, string email) =>
        admin.GetByRole(AriaRole.Row, new() { Name = email });

    private async Task<IPage> LoginPageAsAsync(string email, string password)
    {
        var context = await Browser.NewContextAsync(new() { IgnoreHTTPSErrors = true });
        var page = await context.NewPageAsync();
        await LoginAsync(page, email, password);
        return page;
    }

    // TC-ADM-01: administrator creates a technician, who can then log in and sees the queue
    [Test]
    public async Task Administrator_CanCreateTechnician_WhoCanLogIn()
    {
        var email = UniqueEmail("tech");
        var admin = await OpenLoggedInPageAsync("admin@helpdesk.local");
        await CreateUserAsync(admin, email, "Technician");

        await admin.GotoAsync($"{BaseUrl}/AdminUsers?Search={Uri.EscapeDataString(email)}");
        await Expect(UserRow(admin, email)).ToContainTextAsync("Technician");

        var tech = await LoginPageAsAsync(email, TempPassword);
        await Expect(tech.GetByRole(AriaRole.Link, new() { Name = "Ticket Queue", Exact = true })).ToBeVisibleAsync();
        await tech.Context.CloseAsync();
    }

       // TC-ADM-02: client-side validation on the create-user page
    [Test]
    public async Task CreateUser_WithEmptyForm_ShowsValidationMessages()
    {
        var admin = await OpenLoggedInPageAsync("admin@helpdesk.local");
        await admin.GotoAsync($"{BaseUrl}/AdminUsers/Create");
        await admin.GetByRole(AriaRole.Button, new() { Name = "Create user" }).ClickAsync();

        await Expect(admin.GetByText("Full name is required.")).ToBeVisibleAsync();
        await Expect(admin.GetByText("Email address is required.")).ToBeVisibleAsync();
        await Expect(admin.GetByText("Please select a department.")).ToBeVisibleAsync();
    }

    // TC-ADM-02b: the role rule is enforced by the server
    [Test]
    public async Task CreateUser_WithoutRole_ShowsServerValidationMessage()
    {
        var admin = await OpenLoggedInPageAsync("admin@helpdesk.local");
        await admin.GotoAsync($"{BaseUrl}/AdminUsers/Create");

        // Fill everything correctly so the browser lets the form through to the server.
        await admin.GetByLabel("Full Name").FillAsync("No Role Tester");
        await admin.GetByLabel("Email Address").FillAsync(UniqueEmail("norole"));
        await admin.GetByLabel("Department", new() { Exact = true })
            .SelectOptionAsync(new SelectOptionValue { Label = "Sales" });
        await admin.GetByLabel("Temporary Password").FillAsync(TempPassword);
        await admin.GetByLabel("Confirm Password").FillAsync(TempPassword);
        await admin.GetByLabel("Employee", new() { Exact = true }).UncheckAsync();
        await admin.GetByRole(AriaRole.Button, new() { Name = "Create user" }).ClickAsync();

        await Expect(admin.GetByText("Select at least one role.")).ToBeVisibleAsync();
    }

    // TC-ADM-03: a deactivated user can no longer log in
    [Test]
    public async Task DeactivatedUser_CannotLogIn()
    {
        var email = UniqueEmail("off");
        var admin = await OpenLoggedInPageAsync("admin@helpdesk.local");
        await CreateUserAsync(admin, email, "Employee");

        await admin.GotoAsync($"{BaseUrl}/AdminUsers?Search={Uri.EscapeDataString(email)}");
        await UserRow(admin, email).GetByRole(AriaRole.Link, new() { Name = "Edit" }).ClickAsync();
        await admin.GetByLabel("Account is active").UncheckAsync();
        await admin.GetByRole(AriaRole.Button, new() { Name = "Save changes" }).ClickAsync();
        await Expect(admin.Locator("#status-success")).ToContainTextAsync("was updated");

        var user = await LoginPageAsAsync(email, TempPassword);
        await Expect(user.GetByText("Invalid email or password")).ToBeVisibleAsync();
        await user.Context.CloseAsync();
    }

    // TC-ADM-04: an administrator cannot deactivate their own account
    [Test]
    public async Task Administrator_CannotDeactivateOwnAccount()
    {
        var admin = await OpenLoggedInPageAsync("admin@helpdesk.local");
        await admin.GotoAsync($"{BaseUrl}/AdminUsers?Search=admin@helpdesk.local");
        await UserRow(admin, "admin@helpdesk.local").GetByRole(AriaRole.Link, new() { Name = "Edit" }).ClickAsync();
        await admin.GetByLabel("Account is active").UncheckAsync();
        await admin.GetByRole(AriaRole.Button, new() { Name = "Save changes" }).ClickAsync();

        await Expect(admin.GetByText("You cannot deactivate your own account.")).ToBeVisibleAsync();
    }

    // TC-ADM-05: password reset lets the user log in with the new password
    [Test]
    public async Task Administrator_CanResetPassword()
    {
        var email = UniqueEmail("reset");
        const string newPassword = "Fresh@67890";

        var admin = await OpenLoggedInPageAsync("admin@helpdesk.local");
        await CreateUserAsync(admin, email, "Employee");

        await admin.GotoAsync($"{BaseUrl}/AdminUsers?Search={Uri.EscapeDataString(email)}");
        await UserRow(admin, email).GetByRole(AriaRole.Link, new() { Name = "Reset password" }).ClickAsync();
        await admin.GetByLabel("New Password").FillAsync(newPassword);
        await admin.GetByLabel("Confirm Password").FillAsync(newPassword);
        await admin.GetByRole(AriaRole.Button, new() { Name = "Reset password" }).ClickAsync();
        await Expect(admin.Locator("#status-success")).ToContainTextAsync("was reset");

        var user = await LoginPageAsAsync(email, newPassword);
        await Expect(user.GetByRole(AriaRole.Button, new() { Name = "Log out" })).ToBeVisibleAsync();
        await user.Context.CloseAsync();
    }

    // TC-ADM-06: category CRUD
    [Test]
    public async Task Administrator_CanCreateEditAndDeleteCategory()
    {
        var name = UniqueTitle("Cat");
        var renamed = UniqueTitle("Renamed");

        var admin = await OpenLoggedInPageAsync("admin@helpdesk.local");
        await admin.GotoAsync($"{BaseUrl}/AdminCategories/Create");
        await admin.GetByLabel("Name", new() { Exact = true }).FillAsync(name);
        await admin.GetByRole(AriaRole.Button, new() { Name = "Create category" }).ClickAsync();
        await Expect(admin.Locator("#category-table")).ToContainTextAsync(name);

        await admin.GetByRole(AriaRole.Row, new() { Name = name }).GetByRole(AriaRole.Link, new() { Name = "Edit" }).ClickAsync();
        await admin.GetByLabel("Name", new() { Exact = true }).FillAsync(renamed);
        await admin.GetByRole(AriaRole.Button, new() { Name = "Save changes" }).ClickAsync();
        await Expect(admin.Locator("#category-table")).ToContainTextAsync(renamed);

        admin.Dialog += async (_, dialog) => await dialog.AcceptAsync();
        await admin.GetByRole(AriaRole.Row, new() { Name = renamed }).GetByRole(AriaRole.Button, new() { Name = "Delete" }).ClickAsync();
        await Expect(admin.Locator("#category-table")).Not.ToContainTextAsync(renamed);
    }

    // TC-ADM-07: a category used by a ticket cannot be deleted
    [Test]
    public async Task CategoryInUse_CannotBeDeleted()
    {
        var name = UniqueTitle("InUse");

        var admin = await OpenLoggedInPageAsync("admin@helpdesk.local");
        await admin.GotoAsync($"{BaseUrl}/AdminCategories/Create");
        await admin.GetByLabel("Name", new() { Exact = true }).FillAsync(name);
        await admin.GetByRole(AriaRole.Button, new() { Name = "Create category" }).ClickAsync();

        await LoginAndWaitAsync("emp1@helpdesk.local");
        await SubmitTicketAsync(Page, UniqueTitle("UsesCategory"), category: name);

        admin.Dialog += async (_, dialog) => await dialog.AcceptAsync();
        await admin.GotoAsync($"{BaseUrl}/AdminCategories");
        await admin.GetByRole(AriaRole.Row, new() { Name = name }).GetByRole(AriaRole.Button, new() { Name = "Delete" }).ClickAsync();

        await Expect(admin.Locator("#status-error")).ToContainTextAsync("cannot be deleted");
        await Expect(admin.Locator("#category-table")).ToContainTextAsync(name);
    }

    // TC-ADM-08: soft delete hides a ticket, restore brings it back
    [Test]
    public async Task DeletedTicket_IsHiddenAndCanBeRestored()
    {
        var title = UniqueTitle("Deletable");
        await LoginAndWaitAsync("emp1@helpdesk.local");
        var id = await SubmitTicketAsync(Page, title);

        var admin = await OpenLoggedInPageAsync("admin@helpdesk.local");
        admin.Dialog += async (_, dialog) => await dialog.AcceptAsync();
        await admin.GotoAsync($"{BaseUrl}/Staff/Details/{id}");
        await admin.GetByRole(AriaRole.Button, new() { Name = "Delete ticket" }).ClickAsync();
        await Expect(admin.Locator("#status-success")).ToContainTextAsync("was deleted");

        var hidden = await Page.GotoAsync($"{BaseUrl}/Tickets/Details/{id}");
        Assert.That(hidden!.Status, Is.EqualTo(404));

        await admin.GotoAsync($"{BaseUrl}/AdminTickets/Deleted");
        await admin.GetByRole(AriaRole.Row, new() { Name = title }).GetByRole(AriaRole.Button, new() { Name = "Restore" }).ClickAsync();
        await Expect(admin.Locator("#status-success")).ToContainTextAsync("was restored");

        var visible = await Page.GotoAsync($"{BaseUrl}/Tickets/Details/{id}");
        Assert.That(visible!.Status, Is.EqualTo(200));
    }

    // TC-ADM-09: technicians cannot open administration pages
    [Test]
    public async Task Technician_CannotOpenUserAdministration()
    {
        var tech = await OpenLoggedInPageAsync("tech1@helpdesk.local");
        await tech.GotoAsync($"{BaseUrl}/AdminUsers");

        await Expect(tech).ToHaveURLAsync(new Regex("AccessDenied"));
    }
    // TC-ADM-10: changing a user's roles ends their existing session (no stale privileges)
    [Test]
    public async Task RoleChange_EndsTheUsersExistingSession()
    {
        var email = UniqueEmail("demote");
        var admin = await OpenLoggedInPageAsync("admin@helpdesk.local");
        await CreateUserAsync(admin, email, "Technician");

        var tech = await LoginPageAsAsync(email, TempPassword);
        await tech.GotoAsync($"{BaseUrl}/Staff");
        await Expect(tech.GetByRole(AriaRole.Heading, new() { Name = "Ticket queue" })).ToBeVisibleAsync();

        // The administrator demotes the technician to Employee.
        await admin.GotoAsync($"{BaseUrl}/AdminUsers?Search={Uri.EscapeDataString(email)}");
        await UserRow(admin, email).GetByRole(AriaRole.Link, new() { Name = "Edit" }).ClickAsync();
        await admin.GetByLabel("Technician", new() { Exact = true }).UncheckAsync();
        await admin.GetByLabel("Employee", new() { Exact = true }).CheckAsync();
        await admin.GetByRole(AriaRole.Button, new() { Name = "Save changes" }).ClickAsync();
        await Expect(admin.Locator("#status-success")).ToContainTextAsync("was updated");

        // The old session must not open staff pages any more.
        await tech.GotoAsync($"{BaseUrl}/Staff");
        await Expect(tech).ToHaveURLAsync(new Regex("Account/Login"));
        await tech.Context.CloseAsync();
    }
}