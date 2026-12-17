namespace HelpDesk.Tests.E2E.Pages;

public class TicketCreatePage : BasePage
{
    public TicketCreatePage(IPage page) : base(page) { }

    public ILocator FormHeading => Page.GetByRole(AriaRole.Main).GetByRole(AriaRole.Heading, new() { Name = "Create a ticket", Exact = true });
    public ILocator Title => Page.GetByLabel("Title", new() { Exact = true });
    public ILocator Category => Page.GetByLabel("Category", new() { Exact = true });
    public ILocator Priority => Page.GetByLabel("Priority", new() { Exact = true });
    public ILocator Description => Page.GetByLabel("Describe the problem", new() { Exact = true });
    public ILocator SubmitButton => Page.GetByRole(AriaRole.Button, new() { Name = "Submit ticket", Exact = true });
    public ILocator TitleRequiredError => Page.GetByText("Please enter a title.", new() { Exact = true });
    public ILocator TitleLengthError => Page.GetByText("Title must be between 5 and 150 characters.", new() { Exact = true });
    public ILocator DescriptionLengthError => Page.GetByText("Describe the problem must be between 10 and 4000 characters.", new() { Exact = true });
    public ILocator CategoryRequiredError => Page.GetByText("Please select a category.", new() { Exact = true });

    public Task NavigateAsync() => GotoAsync("/Tickets/Create");

    public async Task FillAsync(string title, string category, string priority, string description)
    {
        await Title.FillAsync(title);
        await Category.SelectOptionAsync(category == "Select a category"
            ? new SelectOptionValue { Value = "0" }
            : new SelectOptionValue { Label = category });
        // The create form intentionally uses descriptive labels (for example,
        // "Medium — Workaround available"). Select by the stable seeded ID so
        // tests can continue to pass the short priority names used by the test plan.
        var priorityId = priority.Trim().ToLowerInvariant() switch
        {
            "critical" => "1",
            "high" => "2",
            "medium" => "3",
            "low" => "4",
            _ => throw new ArgumentOutOfRangeException(nameof(priority), priority,
                "Priority must be Critical, High, Medium, or Low.")
        };
        await Priority.SelectOptionAsync(new SelectOptionValue { Value = priorityId });
        await Description.FillAsync(description);
    }

    public Task ClickSubmitAsync() =>
        SubmitButton.ClickAsync();

    public Task ClickSubmitAndConfirmAsync() =>
        BasePage.ClickAndConfirmAsync(Page, SubmitButton);

    // Submits through the real form and returns the new ticket's ID.
    public async Task<int> SubmitAsync(
        string title, string category = "Hardware", string priority = "Medium")
    {
        return await SubmitAsync(title, category, priority,
            "Automated test: the device does not respond as expected.");
    }

    public async Task<int> SubmitAsync(
        string title, string category, string priority, string description)
    {
        await NavigateAsync();
        await FillAsync(title, category, priority, description);
        await ClickSubmitAndConfirmAsync();
        await Page.WaitForURLAsync(new Regex(@"/Tickets/Details/\d+"));
        return int.Parse(Regex.Match(Page.Url, @"/Tickets/Details/(\d+)").Groups[1].Value);
    }

    }
