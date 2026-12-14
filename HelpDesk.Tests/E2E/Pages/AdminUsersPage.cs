namespace HelpDesk.Tests.E2E.Pages;

public class AdminUsersPage : BasePage
{
    public AdminUsersPage(IPage page) : base(page) { }

    public ILocator Row(string email) => Page.GetByRole(AriaRole.Row, new() { Name = email });
    public ILocator ActiveCheckbox => Page.GetByLabel("Account is active");
    public ILocator Status => Page.Locator("#user-status");
    public new ILocator SuccessMessage => Page.Locator("#status-success");
    public new ILocator ErrorMessage => Page.Locator("#status-error");
    public ILocator CreateFormHeading => Page.GetByRole(AriaRole.Heading, new() { Name = "Create a user", Exact = true });
    public ILocator EditFullName => Page.GetByLabel("Full Name", new() { Exact = true });
    public ILocator EditDepartment => Page.GetByLabel("Department", new() { Exact = true });
    public ILocator Specialization => Page.GetByLabel("Specialization (technicians only)", new() { Exact = true });
    public ILocator UserName => Page.Locator("#user-name");
    public ILocator UserEmail => Page.Locator("#user-email");
    public ILocator UserRoles => Page.Locator("#user-roles");
    public ILocator TechnicianSection => Page.Locator("#technician-section");
    public ILocator RoleSelect => Page.Locator("#roleSelect");


    public async Task DeactivateAsync(string email)
    {
        await OpenEditAsync(email);
        await ActiveCheckbox.UncheckAsync();
        await SaveChangesAsync();
        await Assertions.Expect(SuccessMessage).ToContainTextAsync("was updated");
    }

    public Task NavigateAsync(string? search = null) =>
        GotoAsync(search is null ? "/AdminUsers" : $"/AdminUsers?Search={Uri.EscapeDataString(search)}");

    public Task NavigateToCreateAsync() => GotoAsync("/AdminUsers/Create");

    public Task ClickCreateAsync() =>
        BasePage.ClickAndConfirmAsync(Page, Page.GetByRole(AriaRole.Button, new() { Name = "Create user" }));

    public async Task FillCreateFormAsync(string email, string department, string fullName)
    {
        await Page.GetByLabel("Full Name").FillAsync(fullName);
        await Page.GetByLabel("Email Address").FillAsync(email);
        await Page.GetByLabel("Department", new() { Exact = true })
            .SelectOptionAsync(new SelectOptionValue { Label = department });
        await Page.GetByLabel("Temporary Password").FillAsync(TestConfig.TempPassword);
        await Page.GetByLabel("Confirm Password").FillAsync(TestConfig.TempPassword);
    }

    public async Task SubmitDuplicateAsync(string email, string fullName, string department, string password)
    {
        await NavigateToCreateAsync();
        await Page.GetByLabel("Full Name", new() { Exact = true }).FillAsync(fullName);
        await Page.GetByLabel("Email Address", new() { Exact = true }).FillAsync(email);
        await Page.GetByLabel("Department", new() { Exact = true })
            .SelectOptionAsync(new SelectOptionValue { Label = department });
        await Page.GetByLabel("Temporary Password", new() { Exact = true }).FillAsync(password);
        await Page.GetByLabel("Confirm Password", new() { Exact = true }).FillAsync(password);
        await RoleSelect.SelectOptionAsync(new SelectOptionValue { Label = "Employee" });
        await ClickCreateAsync();
    }

    public async Task CreateAsync(string email, string role = "Employee",
        string department = "Sales", string? fullName = null)
    {
        await NavigateToCreateAsync();
        await FillCreateFormAsync(email, department, fullName ?? "QA " + email[..8]);
        if (role != "Employee")
        {
            await SetRoleAsync(role, true);
        }
        await ClickCreateAsync();
    }

    public async Task SetRoleAsync(string role, bool selected)
    {
        await RoleSelect.SelectOptionAsync(new SelectOptionValue { Label = selected ? role : "Employee" });
    }

    public async Task OpenEditAsync(string email)
    {
        await OpenDetailsAsync(email);
        await Page.GetByRole(AriaRole.Link, new() { Name = "Edit user", Exact = true }).ClickAsync();
    }

    // Clicks a non-link cell, so this also exercises the clickable row.
    public async Task OpenDetailsAsync(string email)
    {
        await NavigateAsync(email);
        await Row(email).Locator("td").Nth(1).ClickAsync();
    }

    public Task SaveChangesAsync() =>
        BasePage.ClickAndConfirmAsync(Page, Page.GetByRole(AriaRole.Button, new() { Name = "Save changes", Exact = true }));

    public async Task FillEditAsync(string fullName, string department)
    {
        await EditFullName.FillAsync(fullName);
        var departmentLabel = department == "HR" ? "Human Resources" : department;
        await EditDepartment.SelectOptionAsync(new SelectOptionValue { Label = departmentLabel });
    }

    public Task AssertDepartmentAsync(string department)
    {
        var departmentLabel = department == "HR" ? "Human Resources" : department;
        return Assertions.Expect(Page.Locator("body")).ToContainTextAsync(departmentLabel);
    }

    public async Task FillSpecializationAsync(string specialization)
    {
        await Specialization.FillAsync(specialization);
    }

    public async Task CreateTechnicianAsync(string email, string fullName, string department, string specialization)
    {
        await NavigateToCreateAsync();
        await FillCreateFormAsync(email, department, fullName);
        await SetRoleAsync("Technician", true);
        await FillSpecializationAsync(specialization);
        await ClickCreateAsync();
    }

    public async Task AssertUserRowAsync(string email, string role, string status)
    {
        var row = Row(email);
        await Assertions.Expect(row).ToBeVisibleAsync();
        await Assertions.Expect(row).ToContainTextAsync(role);
        await Assertions.Expect(row).ToContainTextAsync(status);
    }


    public async Task ResetPasswordAsync(string email, string newPassword)
    {
        await OpenDetailsAsync(email);
        await Page.GetByRole(AriaRole.Link, new() { Name = "Reset password", Exact = true }).ClickAsync();
        await Page.GetByLabel("New Password").FillAsync(newPassword);
        await Page.GetByLabel("Confirm Password").FillAsync(newPassword);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Reset password" }).ClickAsync();
    }
}