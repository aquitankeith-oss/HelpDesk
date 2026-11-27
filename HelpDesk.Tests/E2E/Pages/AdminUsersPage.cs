namespace HelpDesk.Tests.E2E.Pages;

public class AdminUsersPage : BasePage
{
    public AdminUsersPage(IPage page) : base(page) { }

    public ILocator Row(string email) => Page.GetByRole(AriaRole.Row, new() { Name = email });
    public ILocator ActiveCheckbox => Page.GetByLabel("Account is active");

    public Task NavigateAsync(string? search = null) =>
        GotoAsync(search is null ? "/AdminUsers" : $"/AdminUsers?Search={Uri.EscapeDataString(search)}");

    public Task NavigateToCreateAsync() => GotoAsync("/AdminUsers/Create");

    public Task ClickCreateAsync() =>
        Page.GetByRole(AriaRole.Button, new() { Name = "Create user" }).ClickAsync();

    public async Task FillCreateFormAsync(string email, string department, string fullName)
    {
        await Page.GetByLabel("Full Name").FillAsync(fullName);
        await Page.GetByLabel("Email Address").FillAsync(email);
        await Page.GetByLabel("Department", new() { Exact = true })
            .SelectOptionAsync(new SelectOptionValue { Label = department });
        await Page.GetByLabel("Temporary Password").FillAsync(TestConfig.TempPassword);
        await Page.GetByLabel("Confirm Password").FillAsync(TestConfig.TempPassword);
    }

    public async Task CreateAsync(string email, string role = "Employee",
        string department = "Sales", string? fullName = null)
    {
        await NavigateToCreateAsync();
        await FillCreateFormAsync(email, department, fullName ?? "QA " + email[..8]);
        if (role != "Employee")   // Employee is ticked by default
        {
            await SetRoleAsync("Employee", false);
            await SetRoleAsync(role, true);
        }
        await ClickCreateAsync();
    }

    public async Task SetRoleAsync(string role, bool selected)
    {
        var box = Page.GetByLabel(role, new() { Exact = true });
        if (selected) await box.CheckAsync(); else await box.UncheckAsync();
    }

    public async Task OpenEditAsync(string email)
    {
        await NavigateAsync(email);
        await Row(email).GetByRole(AriaRole.Link, new() { Name = "Edit" }).ClickAsync();
    }

    public async Task OpenDetailsAsync(string email)
    {
        await NavigateAsync(email);
        await Row(email).GetByRole(AriaRole.Link, new() { Name = "View", Exact = true }).ClickAsync();
    }

    public Task SaveChangesAsync() =>
        Page.GetByRole(AriaRole.Button, new() { Name = "Save changes" }).ClickAsync();

    public async Task ResetPasswordAsync(string email, string newPassword)
    {
        await NavigateAsync(email);
        await Row(email).GetByRole(AriaRole.Link, new() { Name = "Reset password" }).ClickAsync();
        await Page.GetByLabel("New Password").FillAsync(newPassword);
        await Page.GetByLabel("Confirm Password").FillAsync(newPassword);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Reset password" }).ClickAsync();
    }
}