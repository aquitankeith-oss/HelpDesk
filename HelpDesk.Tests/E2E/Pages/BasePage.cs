namespace HelpDesk.Tests.E2E.Pages;

public abstract class BasePage
{
    protected readonly IPage Page;

    protected BasePage(IPage page)
    {
        Page = page;
        Page.SetDefaultTimeout(TestConfig.DefaultTimeout);
    }

    // Shared by every page (navbar and status banners)
    public ILocator LogoutButton => Page.GetByRole(AriaRole.Button, new() { Name = "Log out" });
    public ILocator SuccessMessage => Page.Locator("#status-success");
    public ILocator ErrorMessage => Page.Locator("#status-error");

    public string CurrentUrl => Page.Url;

    protected Task<IResponse?> GotoAsync(string path) =>
        Page.GotoAsync($"{TestConfig.BaseUrl}{path}");
}