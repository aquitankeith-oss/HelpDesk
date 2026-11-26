namespace HelpDesk.Tests.E2E.Pages;

public class RegisterPage : BasePage
{
    public RegisterPage(IPage page) : base(page) { }

    private ILocator FullName => Page.GetByLabel("Full Name");
    private ILocator Email => Page.GetByLabel("Email Address");
    private ILocator Department => Page.GetByLabel("Department", new() { Exact = true });
    private ILocator Password => Page.GetByLabel("Password", new() { Exact = true });
    private ILocator ConfirmPassword => Page.GetByLabel("Confirm Password");
    private ILocator CreateAccountButton => Page.GetByRole(AriaRole.Button, new() { Name = "Create account" });

    public ILocator Form => Page.Locator("main form");   // AccessControlTests injects hidden fields here

    public Task NavigateAsync() => GotoAsync("/Account/Register");

    public async Task FillAsync(string fullName, string email, string department, string password, string confirm)
    {
        await FullName.FillAsync(fullName);
        await Email.FillAsync(email);
        await Department.SelectOptionAsync(new SelectOptionValue { Label = department });
        await Password.FillAsync(password);
        await ConfirmPassword.FillAsync(confirm);
    }

    public Task SubmitAsync() => CreateAccountButton.ClickAsync();

    // Fills the passwords only (used by the mismatched-password test).
    public async Task FillPasswordsAsync(string password, string confirm)
    {
        await Password.FillAsync(password);
        await ConfirmPassword.FillAsync(confirm);
    }

    // Registers a brand-new employee and returns the email. Page ends up signed in.
    public async Task<string> RegisterNewAsync(
        string fullName = "Dashboard Tester", string emailPrefix = "emp",
        string password = TestConfig.NewUserPassword, string department = "Sales")
    {
        var email = TestData.UniqueEmail(emailPrefix);
        await NavigateAsync();
        await FillAsync(fullName, email, department, password, password);
        await SubmitAsync();
        return email;
    }
}