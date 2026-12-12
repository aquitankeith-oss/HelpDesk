
namespace HelpDesk.Tests.E2E.Tests.Admin;

[TestFixture]
[Category("admin")]
public class AdminTechnicianTests : BaseTest
{
    // Creates a technician through the real form. The admin window is returned so a test can keep using it.
    private async Task<(IPage Admin, AdminTechniciansPage Techs, string Email, string Name)> CreateTechnicianAsync(
        string prefix, string? specialization = null)
    {
        var email = UniqueEmail(prefix);
        var name = UniqueTitle("Tech");
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var techs = new AdminTechniciansPage(admin);

        await techs.CreateAsync(name, email, specialization: specialization);
        await Expect(techs.SuccessMessage).ToContainTextAsync("was created");
        return (admin, techs, email, name);
    }

    [Test]
    [Description("TC-ADM-40: a new technician appears in the list and can log in")]
    public async Task NewTechnician_AppearsInList_AndCanLogIn()
    {
        var (_, techs, email, _) = await CreateTechnicianAsync("tech", "Network support");

        await techs.NavigateAsync(email);
        await Expect(techs.Row(email)).ToContainTextAsync("Network support");
        await Expect(techs.Row(email)).ToContainTextAsync("Active");

        var tech = await OpenLoggedInPageAsync(email, TestConfig.TempPassword);
        await Expect(tech.GetByRole(AriaRole.Link, new() { Name = "Ticket Queue", Exact = true })).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-ADM-41: the create-technician form validates its fields")]
    public async Task CreateTechnician_WithEmptyForm_ShowsValidationMessages()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var techs = new AdminTechniciansPage(admin);
        await techs.NavigateToCreateAsync();
        await techs.ClickCreateAsync();

        await Expect(admin.GetByText("Full name is required.")).ToBeVisibleAsync();
        await Expect(admin.GetByText("Email address is required.")).ToBeVisibleAsync();
        await Expect(admin.GetByText("Please select a department.")).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-ADM-42: a technician created here has only the Technician role")]
    public async Task NewTechnician_HasOnlyTechnicianRole()
    {
        var (admin, _, email, _) = await CreateTechnicianAsync("role");

        var users = new AdminUsersPage(admin);
        await users.NavigateAsync(email);
        await Expect(users.Row(email)).ToContainTextAsync("Technician");
        await Expect(users.Row(email)).Not.ToContainTextAsync("Administrator");
        await Expect(users.Row(email)).Not.ToContainTextAsync("Employee");
    }

    [Test]
    [Description("TC-ADM-43: a duplicate email is rejected")]
    public async Task DuplicateEmail_IsRejected()
    {
        var (admin, techs, email, _) = await CreateTechnicianAsync("dup");

        await techs.CreateAsync(UniqueTitle("Tech"), email);
        await Expect(admin.Locator("body")).ToContainTextAsync("already taken");
    }

    [Test]
    [Description("TC-ADM-44: editing a technician updates the profile")]
    public async Task EditTechnician_UpdatesProfile()
    {
        var (admin, techs, email, _) = await CreateTechnicianAsync("edit", "Email");

        await techs.OpenEditAsync(email);
        await admin.GetByLabel("Specialization").FillAsync("Printers");
        await admin.GetByLabel("Accepting tickets").UncheckAsync();
        await techs.SaveChangesAsync();
        await Expect(techs.SuccessMessage).ToContainTextAsync("was updated");

        await techs.OpenDetailsAsync(email);
        await Expect(admin.Locator("#technician-specialization")).ToHaveTextAsync("Printers");
        await Expect(admin.Locator("#technician-availability")).ToHaveTextAsync("Not accepting tickets");
    }

    [Test]
    [Description("TC-ADM-45: a technician who is not accepting tickets cannot be chosen for assignment")]
    public async Task UnavailableTechnician_IsNotOfferedForAssignment()
    {
        var (admin, techs, email, name) = await CreateTechnicianAsync("away");

        await techs.OpenEditAsync(email);
        await admin.GetByLabel("Accepting tickets").UncheckAsync();
        await techs.SaveChangesAsync();
        await Expect(techs.SuccessMessage).ToContainTextAsync("was updated");

        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("Away"));

        await new StaffTicketPage(admin).NavigateAsync(id);
        await Expect(admin.GetByLabel("Technician", new() { Exact = true })).Not.ToContainTextAsync(name);
    }

    [Test]
    [Description("TC-ADM-46: a technician can be deactivated and activated again")]
    public async Task Technician_CanBeDeactivatedAndReactivated()
    {
        var (_, techs, email, _) = await CreateTechnicianAsync("toggle");

        await techs.NavigateAsync(email);
        await techs.DeactivateAsync(email);
        await Expect(techs.SuccessMessage).ToContainTextAsync("was deactivated");
        await Expect(techs.Row(email)).ToContainTextAsync("Inactive");

        var blocked = await OpenLoginAttemptPageAsync(email, TestConfig.TempPassword);
        await Expect(blocked.GetByText("Invalid email or password")).ToBeVisibleAsync();

        await techs.ActivateAsync(email);
        await Expect(techs.SuccessMessage).ToContainTextAsync("was activated");

        var again = await OpenLoggedInPageAsync(email, TestConfig.TempPassword);
        await Expect(new LoginPage(again).LogoutButton).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-ADM-47: workload counts open tickets, and a busy technician cannot be deactivated")]
    public async Task BusyTechnician_ShowsWorkload_AndCannotBeDeactivated()
    {
        var (admin, techs, email, name) = await CreateTechnicianAsync("busy");

        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("Busy"));

        var staff = new StaffTicketPage(admin);
        await staff.NavigateAsync(id);
        await staff.AssignAsync(name);
        await Expect(staff.SuccessMessage).ToContainTextAsync("was assigned");

        await techs.NavigateAsync(email);
        await Expect(techs.OpenCount(email)).ToHaveTextAsync("1");

        await techs.DeactivateAsync(email);
        await Expect(techs.ErrorMessage).ToContainTextAsync("active ticket");
        await Expect(techs.Row(email)).Not.ToContainTextAsync("Inactive");

        await techs.OpenDetailsAsync(email);
        await Expect(admin.Locator("#technician-open-tickets")).ToContainTextAsync($"HD-{id:D6}");
        await Expect(admin.Locator("#tech-open")).ToHaveTextAsync("1");
    }

    [Test]
    [Description("TC-ADM-48: technicians can be searched")]
    public async Task Technicians_CanBeSearched()
    {
        var (_, techs, email, _) = await CreateTechnicianAsync("find");

        await techs.NavigateAsync(email);
        await Expect(techs.Row(email)).ToBeVisibleAsync();

        await techs.NavigateAsync("zzz-no-such-technician");
        await Expect(techs.Table_Empty).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-ADM-49: unknown technicians return 404")]
    public async Task UnknownTechnician_Returns404()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);

        var details = await admin.GotoAsync($"{TestConfig.BaseUrl}/AdminTechnicians/Details/999999");
        Assert.That(details!.Status, Is.EqualTo(404));

        var edit = await admin.GotoAsync($"{TestConfig.BaseUrl}/AdminTechnicians/Edit/999999");
        Assert.That(edit!.Status, Is.EqualTo(404));
    }
}