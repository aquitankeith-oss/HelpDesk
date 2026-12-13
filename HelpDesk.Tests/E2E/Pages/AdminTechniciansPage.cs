namespace HelpDesk.Tests.E2E.Pages;

public class AdminTechniciansPage : BasePage
{
    public AdminTechniciansPage(IPage page) : base(page) { }

    public ILocator Row(string email) => Page.GetByRole(AriaRole.Row, new() { Name = email });
    public ILocator OpenCount(string email) => Row(email).Locator(".open-count");

    public ILocator Table_Empty => Page.GetByText("No technicians match your search.");

    public Task NavigateAsync(string? search = null) =>
        GotoAsync(search is null ? "/AdminTechnicians" : $"/AdminTechnicians?Search={Uri.EscapeDataString(search)}");

    public Task NavigateToCreateAsync() => GotoAsync("/AdminTechnicians/Create");

    public Task ClickCreateAsync() =>
        Page.GetByRole(AriaRole.Button, new() { Name = "Create technician" }).ClickAsync();

    public async Task FillCreateFormAsync(
        string fullName, string email, string department = "IT Support", string? specialization = null)
    {
        await Page.GetByLabel("Full Name").FillAsync(fullName);
        await Page.GetByLabel("Email Address").FillAsync(email);
        await Page.GetByLabel("Department", new() { Exact = true })
            .SelectOptionAsync(new SelectOptionValue { Label = department });
        await Page.GetByLabel("Temporary Password").FillAsync(TestConfig.TempPassword);
        await Page.GetByLabel("Confirm Password").FillAsync(TestConfig.TempPassword);
        if (specialization is not null)
        {
            await Page.GetByLabel("Specialization").FillAsync(specialization);
        }
    }

    public async Task CreateAsync(
        string fullName, string email, string department = "IT Support", string? specialization = null)
    {
        await NavigateToCreateAsync();
        await FillCreateFormAsync(fullName, email, department, specialization);
        await ClickCreateAsync();
    }

    public async Task OpenEditAsync(string email)
    {
        await NavigateAsync(email);
        await Row(email).GetByRole(AriaRole.Link, new() { Name = "Edit", Exact = true }).ClickAsync();
    }

    public async Task OpenDetailsAsync(string email)
    {
        await NavigateAsync(email);
        await Row(email).GetByRole(AriaRole.Link, new() { Name = "View", Exact = true }).ClickAsync();
    }

    public Task SaveChangesAsync() =>
        Page.GetByRole(AriaRole.Button, new() { Name = "Save changes" }).ClickAsync();

    // Deactivate asks for confirmation; accept it for the duration of the click only.
    public async Task DeactivateAsync(string email)
    {
        EventHandler<IDialog> accept = async (_, dialog) => await dialog.AcceptAsync();
        Page.Dialog += accept;
        try
        {
            await Row(email).GetByRole(AriaRole.Button, new() { Name = "Deactivate", Exact = true }).ClickAsync();
        }
        finally
        {
            Page.Dialog -= accept;
        }
    }

    public Task ActivateAsync(string email) =>
        Row(email).GetByRole(AriaRole.Button, new() { Name = "Activate", Exact = true }).ClickAsync();
}
