namespace HelpDesk.Tests.E2E.Pages;

public class ProfilePage : BasePage
{
    public ProfilePage(IPage page) : base(page) { }

    public ILocator FullName => Page.GetByLabel("Full Name", new() { Exact = true });
    public ILocator Email => Page.Locator("#profile-email");
    public ILocator Department => Page.Locator("dt", new() { HasText = "Department" }).Locator("+ dd");
    public ILocator RolesContainer => Page.Locator("dt", new() { HasText = "Role" }).Locator("+ dd");
    public ILocator EmployeeRole => RolesContainer.GetByText("Employee", new() { Exact = true });
    public ILocator Roles => RolesContainer.Locator(".badge");

    public async Task AssertProfileAsync(string fullName, string email, string department)
    {
        await Assertions.Expect(FullName).ToHaveValueAsync(fullName);
        await Assertions.Expect(Email).ToHaveTextAsync(email);
        await Assertions.Expect(Department).ToHaveTextAsync(department);
        await Assertions.Expect(EmployeeRole).ToBeVisibleAsync();
        await Assertions.Expect(Roles).ToHaveCountAsync(1);
    }


    public Task NavigateAsync() => GotoAsync("/Account/Profile");
}
