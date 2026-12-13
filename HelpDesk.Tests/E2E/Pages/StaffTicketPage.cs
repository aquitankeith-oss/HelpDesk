namespace HelpDesk.Tests.E2E.Pages;

public class StaffTicketPage : BasePage
{
    public StaffTicketPage(IPage page) : base(page) { }

    public ILocator Status => Page.Locator("#ticket-status");
    public ILocator TicketPriority => Page.Locator(".td-overview-facts .td-overview-fact", new() { HasText = "Priority" }).Locator(".td-fact-value");
    public ILocator AssignedTo => Page.Locator("#assigned-to");
    public ILocator AssignmentHistory => Page.Locator("#assignment-history");
    public ILocator Timeline => Page.Locator("#timeline");
    public ILocator ResolutionRecord => Page.Locator("#resolution-record");

    public ILocator ClaimButton => Page.GetByRole(AriaRole.Button, new() { Name = "Claim ticket", Exact = true });
    public ILocator AssignButton => Page.GetByRole(AriaRole.Button, new() { Name = "Assign ticket" });
    public ILocator ResolveButton => Page.GetByRole(AriaRole.Button, new() { Name = "Resolve ticket", Exact = true });
    public ILocator WaitingButton => Page.GetByRole(AriaRole.Button, new() { Name = "Request user response", Exact = true });
    public ILocator ResumeButton => Page.GetByRole(AriaRole.Button, new() { Name = "Resume work", Exact = true });
    public ILocator TroubleshootingSteps => Page.GetByLabel("Troubleshooting steps", new() { Exact = true });
    public ILocator TroubleshootingStepsLengthError => Page.GetByText("Troubleshooting steps taken must be between 10 and 2000 characters.", new() { Exact = true });
    public ILocator RootCause => Page.GetByLabel("Root cause", new() { Exact = true });
    public ILocator ResolutionDescription => Page.GetByLabel("Resolution", new() { Exact = true });
    public new ILocator ErrorMessage => Page.Locator("#status-error");
    public ILocator Table => Page.Locator("#ticket-table");

    public Task OpenQueueAsync(string? search = null) =>
        GotoAsync(search is null ? "/Staff?View=Queue" : $"/Staff?View=Queue&Search={Uri.EscapeDataString(search)}");

    public Task OpenMineAsync(string? search = null) =>
        GotoAsync(search is null ? "/Staff?View=Mine" : $"/Staff?View=Mine&Search={Uri.EscapeDataString(search)}");

    private async Task ExpandActionAsync(string summaryText)
    {
        var action = Page.Locator("details.td-action-item").Filter(new() { HasText = summaryText });
        if (await action.GetAttributeAsync("open") is null)
        {
            await action.Locator("summary").ClickAsync();
        }
    }

    public ILocator RowForTitle(string title) =>
        Page.Locator("#ticket-table tbody tr", new() { HasText = title });

    public async Task FillResolutionAsync(string steps, string? rootCause, string description)
    {
        await ExpandActionAsync("Resolve ticket");
        await TroubleshootingSteps.FillAsync(steps);
        await RootCause.FillAsync(rootCause ?? "");
        await ResolutionDescription.FillAsync(description);
    }

    public Task ClickResolveAndWaitAsync() =>
        ResolveButton.ClickAsync();

    public async Task SubmitResolutionAsync(string steps, string? rootCause, string description)
    {
        await FillResolutionAsync(steps, rootCause, description);
        await BasePage.ClickAndConfirmAsync(Page, ResolveButton);
    }

    public ILocator DeleteButton => Page.GetByRole(AriaRole.Button, new() { Name = "Delete ticket" });
    public ILocator CloseButton => Page.GetByRole(AriaRole.Button, new() { Name = "Close ticket" });

    public Task<IResponse?> NavigateAsync(int id) => GotoAsync($"/Staff/Details/{id}");

    public Task ClaimAsync() =>
        BasePage.ClickAndConfirmAsync(Page, ClaimButton);

    public async Task AssignAsync(string technicianName)
    {
        await ExpandActionAsync("Assign technician");
        await Page.GetByLabel("Technician", new() { Exact = true })
            .SelectOptionAsync(new SelectOptionValue { Label = technicianName });
        await BasePage.ClickAndConfirmAsync(Page, AssignButton);
    }

    public async Task PostUpdateAsync(string entryType, string message)
    {
        await Page.GetByLabel("Message type", new() { Exact = true }).SelectOptionAsync(new SelectOptionValue { Label = entryType });
        await Page.GetByLabel("Write a message", new() { Exact = true }).FillAsync(message);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Post update" }).ClickAsync();
    }

    public async Task ResolveAsync(string description, string? rootCause = null, string? steps = null)
    {
        await ExpandActionAsync("Resolve ticket");
        await TroubleshootingSteps.FillAsync(steps ?? "Checked the device, the logs, and the configuration.");
        if (rootCause is not null)
            await RootCause.FillAsync(rootCause);
        await ResolutionDescription.FillAsync(description);
        await BasePage.ClickAndConfirmAsync(Page, ResolveButton);
    }

    public Task ClickResolveAsync() => ResolveButton.ClickAsync();   // for the empty-form validation tests

    public async Task MarkWaitingForUserAsync(string? explanation = null)
    {
        await ExpandActionAsync("Request additional information");
        if (explanation is not null)
            await Page.GetByLabel("What do you need from the requester?", new() { Exact = true }).FillAsync(explanation);
        await BasePage.ClickAndConfirmAsync(Page, WaitingButton);
    }

    public Task DeleteAsync() =>
        BasePage.ClickAndConfirmAsync(Page, DeleteButton);

    public Task CloseAsync() =>
        BasePage.ClickAndConfirmAsync(Page, CloseButton);

    public async Task ClassifyAsync(string priority)
    {
        await ExpandActionAsync("Category and priority");
        await Page.GetByLabel("Priority", new() { Exact = true }).SelectOptionAsync(new SelectOptionValue { Label = priority });
        await Page.GetByRole(AriaRole.Button, new() { Name = "Update category and priority", Exact = true }).ClickAsync();
    }
}
