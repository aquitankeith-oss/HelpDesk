namespace HelpDesk.Tests.E2E.Pages;

public class ProfilePage : BasePage
{
    public ProfilePage(IPage page) : base(page) { }

    public ILocator FullName => Page.GetByLabel("Full Name", new() { Exact = true });
    public ILocator Email => Page.Locator("#profile-email");
    public ILocator Department => Page.Locator("dt", new() { HasText = "Department" }).Locator("+ dd");
    public ILocator RolesContainer => Page.Locator("dt", new() { HasText = "Role" }).Locator("+ dd");
    public ILocator EmployeeRole => RolesContainer.GetByText("Employee", new() { Exact = true });

    public ILocator Roles => RolesContainer;

    public async Task AssertProfileAsync(string fullName, string email, string department)
    {
        await Assertions.Expect(FullName).ToHaveValueAsync(fullName);
        await Assertions.Expect(Email).ToHaveTextAsync(email);
        await Assertions.Expect(Department).ToHaveTextAsync(department);
        await Assertions.Expect(EmployeeRole).ToBeVisibleAsync();
        await Assertions.Expect(RolesContainer.Locator(".badge")).ToHaveCountAsync(1);
    }

    public ILocator Roles => Page.Locator("dt", new() { HasText = "Roles" }).Locator("+ dd").Locator(".badge");

    public Task NavigateAsync() => GotoAsync("/Account/Profile");
}
