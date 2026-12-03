namespace HelpDesk.Tests.E2E.Tests.Admin;

[TestFixture]
[Category("admin")]
public class AdminUserDetailsTests : BaseTest
{
    [Test]
    [Description("TC-ADM-50: the details page shows the account")]
    public async Task UserDetails_ShowsAccountInformation()
    {
        var email = UniqueEmail("detail");
        var name = UniqueTitle("Detail");
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);
        await CreateUserAsync(admin, email, "Employee", "Finance", name);

        await users.OpenDetailsAsync(email);
        await Expect(admin.Locator("#user-name")).ToHaveTextAsync(name);
        await Expect(admin.Locator("#user-email")).ToHaveTextAsync(email);
        await Expect(admin.Locator("#user-roles")).ToContainTextAsync("Employee");
        await Expect(admin.Locator("#user-status")).ToContainTextAsync("Active");
        await Expect(admin.Locator("body")).ToContainTextAsync("Finance");
    }

    [Test]
    [Description("TC-ADM-51: a technician's details include the technician profile")]
    public async Task TechnicianDetails_ShowTechnicianSection()
    {
        var email = UniqueEmail("techdetail");
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);
        await CreateUserAsync(admin, email, "Technician");

        await users.OpenDetailsAsync(email);
        await Expect(admin.Locator("#technician-section")).ToContainTextAsync("Open tickets assigned");
    }

    [Test]
    [Description("TC-ADM-52: a deactivated user shows as inactive on the details page")]
    public async Task DeactivatedUser_ShowsInactive()
    {
        var email = UniqueEmail("inactive");
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);
        await CreateUserAsync(admin, email, "Employee");

        await users.OpenEditAsync(email);
        await users.ActiveCheckbox.UncheckAsync();
        await users.SaveChangesAsync();
        await Expect(users.SuccessMessage).ToContainTextAsync("was updated");

        await users.OpenDetailsAsync(email);
        await Expect(admin.Locator("#user-status")).ToContainTextAsync("Inactive");
    }

    [Test]
    [Description("TC-ADM-53: the details page of your own account says so")]
    public async Task OwnAccount_ShowsNotice()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await new AdminUsersPage(admin).OpenDetailsAsync(TestConfig.AdminEmail);
        await Expect(admin.GetByText("This is your own account.")).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-ADM-54: the Edit button on the details page opens the edit form")]
    public async Task DetailsPage_EditButton_OpensEditForm()
    {
        var email = UniqueEmail("toedit");
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);
        await CreateUserAsync(admin, email, "Employee");

        await users.OpenDetailsAsync(email);
        await admin.GetByRole(AriaRole.Link, new() { Name = "Edit", Exact = true }).ClickAsync();
        await Expect(admin).ToHaveURLAsync(new Regex("AdminUsers/Edit"));
    }

    [Test]
    [Description("TC-ADM-55: an unknown user returns 404")]
    public async Task UnknownUser_Returns404()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var response = await admin.GotoAsync($"{TestConfig.BaseUrl}/AdminUsers/Details/999999");
        Assert.That(response!.Status, Is.EqualTo(404));
    }

    [Test]
    [Description("TC-ADM-56: users can be searched")]
    public async Task Users_CanBeSearched()
    {
        var email = UniqueEmail("search");
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);
        await CreateUserAsync(admin, email, "Employee");

        await users.NavigateAsync(email);
        await Expect(users.Row(email)).ToBeVisibleAsync();

        await users.NavigateAsync("zzz-no-such-person");
        await Expect(admin.GetByText("No users match your search.")).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-ADM-57: the role filter narrows the user list")]
    public async Task RoleFilter_NarrowsTheList()
    {
        var email = UniqueEmail("filter");
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);
        await CreateUserAsync(admin, email, "Employee");

        await admin.GotoAsync($"{TestConfig.BaseUrl}/AdminUsers?Search={Uri.EscapeDataString(email)}&Role=Technician");
        await Expect(admin.GetByText("No users match your search.")).ToBeVisibleAsync();

        await admin.GotoAsync($"{TestConfig.BaseUrl}/AdminUsers?Search={Uri.EscapeDataString(email)}&Role=Employee");
        await Expect(users.Row(email)).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-ADM-58: an administrator cannot remove their own Administrator role")]
    public async Task Administrator_CannotRemoveOwnAdministratorRole()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var users = new AdminUsersPage(admin);

        await users.OpenEditAsync(TestConfig.AdminEmail);
        await users.SetRoleAsync("Employee", true);        // so the form has at least one role
        await users.SetRoleAsync("Administrator", false);
        await users.SaveChangesAsync();

        await Expect(admin.GetByText("You cannot remove your own Administrator role.")).ToBeVisibleAsync();
    }
}