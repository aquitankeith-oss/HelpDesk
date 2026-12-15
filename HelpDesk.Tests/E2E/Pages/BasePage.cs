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

    public static async Task ClickAndConfirmAsync(IPage page, ILocator trigger)
    {
        await trigger.ClickAsync();

        var confirmButton = page.Locator("#appConfirmationAccept");
        try
        {
            // The confirmation script normally opens the shared modal. If it is unavailable,
            // the browser submits the form normally; do not wait 30 seconds for a modal that
            // cannot appear. The calling test still verifies the resulting server-side state.
            await confirmButton.WaitForAsync(new()
            {
                State = WaitForSelectorState.Visible,
                Timeout = 2000
            });
            await confirmButton.ClickAsync();
        }
        catch (PlaywrightException ex) when (ex.Message.Contains("Timeout", StringComparison.OrdinalIgnoreCase))
        {
            // No modal was opened. Allow the native form submission to complete.
        }
    }

    public string CurrentUrl => Page.Url;

    protected Task<IResponse?> GotoAsync(string path) =>
        Page.GotoAsync($"{TestConfig.BaseUrl}{path}");
}