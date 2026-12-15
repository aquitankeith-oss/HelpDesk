namespace HelpDesk.Tests.E2E.Pages;

public class LoginPage : BasePage
{
    public LoginPage(IPage page) : base(page) { }

    private ILocator EmailInput => Page.GetByLabel("Email Address", new() { Exact = true });
    private ILocator PasswordInput => Page.GetByLabel("Password", new() { Exact = true });
    private ILocator LoginButton => Page.GetByRole(AriaRole.Button, new() { Name = "Log in", Exact = true });

    public ILocator ValidationSummary => Page.Locator(".validation-summary-errors");
    public ILocator FormHeading => Page.GetByRole(AriaRole.Heading, new() { Name = "Log in to the Help Desk", Exact = true });
    public ILocator ShowPasswordButton => Page.GetByRole(AriaRole.Button, new() { Name = "Show password" });
    public ILocator SubmitButton => LoginButton;

    public Task SubmitAsync() => LoginButton.ClickAsync();

    public async Task FillAsync(string email, string password)
    {
        await EmailInput.FillAsync(email);
        await PasswordInput.FillAsync(password);
    }

    public async Task SubmitEmptyAsyncWithRequiredFields()
    {
        await SubmitEmptyAsync();
    }

    public ILocator EmailError => Page.GetByText("Email address is required.", new() { Exact = true });
    public ILocator PasswordError => Page.GetByText("Password is required.", new() { Exact = true });

    public ILocator FailedLoginMessage => Page.GetByText("Invalid email or password, or the account is inactive.", new() { Exact = true });
    public ILocator LockoutMessage => Page.GetByText("Too many failed attempts. Please try again in a few minutes.", new() { Exact = true });

    public async Task SubmitAndWaitForValidationAsync(string email, string password)
    {
        await FillAsync(email, password);
        await SubmitAsync();
    }

    public async Task SubmitEmptyAsyncWithErrors()
    {
        await SubmitEmptyAsync();
    }

    public ILocator HidePasswordButton => Page.GetByRole(AriaRole.Button, new() { Name = "Hide password" });
    public ILocator PasswordField => PasswordInput;   // for type="password"/"text" checks

    public Task NavigateAsync(string? returnUrl = null) =>
        GotoAsync(returnUrl is null ? "/Account/Login"
                                    : $"/Account/Login?returnUrl={Uri.EscapeDataString(returnUrl)}");

    public async Task LoginAsync(string email, string password = TestConfig.DemoPassword)
    {
        await EmailInput.FillAsync(email);
        await PasswordInput.FillAsync(password);
        await LoginButton.ClickAsync();
    }

    public async Task NavigateAndLoginAsync(string email, string password = TestConfig.DemoPassword)
    {
        await NavigateAsync();
        await LoginAsync(email, password);
    }

    public Task SubmitEmptyAsync() => LoginButton.ClickAsync();

    public async Task<string> GetFailedLoginMessageAsync(string email, string password)
    {
        await NavigateAndLoginAsync(email, password);
        await Assertions.Expect(ValidationSummary).ToBeVisibleAsync();
        return (await ValidationSummary.InnerTextAsync()).Trim();
    }
}