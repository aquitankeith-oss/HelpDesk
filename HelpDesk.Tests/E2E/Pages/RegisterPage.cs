namespace HelpDesk.Tests.E2E.Pages;

public class RegisterPage : BasePage
{
    public RegisterPage(IPage page) : base(page) { }

    public ILocator FullName => Page.GetByLabel("Full Name");
    public ILocator Email => Page.GetByLabel("Email Address");
    public ILocator Department => Page.GetByLabel("Department", new() { Exact = true });
    public ILocator Password => Page.GetByLabel("Password", new() { Exact = true });
    public ILocator ConfirmPassword => Page.GetByLabel("Confirm Password");
    public ILocator CreateAccountButton => Page.GetByRole(AriaRole.Button, new() { Name = "Create account", Exact = true });

    public ILocator Form => Page.Locator("main form");
    public ILocator FormHeading => Page.GetByRole(AriaRole.Heading, new() { Name = "Create your employee account", Exact = true });
    public ILocator SubmitButton => CreateAccountButton;
    public ILocator LengthError => Page.GetByText("Password must be at least 8 characters long.", new() { Exact = true });
    public ILocator SymbolError => Page.GetByText("Passwords must have at least one non alphanumeric character.", new() { Exact = true });
    public ILocator DuplicateEmailError => Page.GetByText("An account with this email address already exists.", new() { Exact = true });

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

    public async Task FillPasswordsAsync(string password, string confirm)
    {
        await Password.FillAsync(password);
        await ConfirmPassword.FillAsync(confirm);
    }

    public async Task LogoutAsync()
    {
        await LogoutButton.ClickAsync();
    }

    public async Task AssertDepartmentAsync(string department)
    {
        await Assertions.Expect(Department.Locator("option:checked")).ToHaveTextAsync(department);
    }

    public Task SubmitEmptyAsync() => SubmitAsync();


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
