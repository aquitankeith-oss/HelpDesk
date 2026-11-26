namespace HelpDesk.Tests.E2E.Pages;

public class StaffTicketPage : BasePage
{
    public StaffTicketPage(IPage page) : base(page) { }

    public ILocator Status => Page.Locator("#ticket-status");
    public ILocator AssignedTo => Page.Locator("#assigned-to");
    public ILocator AssignmentHistory => Page.Locator("#assignment-history");
    public ILocator Timeline => Page.Locator("#timeline");
    public ILocator ResolutionRecord => Page.Locator("#resolution-record");

    public ILocator ClaimButton => Page.GetByRole(AriaRole.Button, new() { Name = "Claim this ticket" });
    public ILocator AssignButton => Page.GetByRole(AriaRole.Button, new() { Name = "Assign ticket" });
    public ILocator ResolveButton => Page.GetByRole(AriaRole.Button, new() { Name = "Resolve ticket" });
    public ILocator DeleteButton => Page.GetByRole(AriaRole.Button, new() { Name = "Delete ticket" });
    public ILocator CloseButton => Page.GetByRole(AriaRole.Button, new() { Name = "Close ticket" });

    public Task<IResponse?> NavigateAsync(int id) => GotoAsync($"/Staff/Details/{id}");

    public Task ClaimAsync() => ClaimButton.ClickAsync();

    public async Task AssignAsync(string technicianName)
    {
        await Page.GetByLabel("Technician", new() { Exact = true })
            .SelectOptionAsync(new SelectOptionValue { Label = technicianName });
        await AssignButton.ClickAsync();
    }

    public async Task PostUpdateAsync(string entryType, string message)
    {
        await Page.GetByLabel("Entry type").SelectOptionAsync(new SelectOptionValue { Label = entryType });
        await Page.GetByLabel("Message to add").FillAsync(message);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Post update" }).ClickAsync();
    }

    public async Task ResolveAsync(string description, string? rootCause = null, string? steps = null)
    {
        await Page.GetByLabel("Troubleshooting steps taken")
            .FillAsync(steps ?? "Checked the device, the logs, and the configuration.");
        if (rootCause is not null)
            await Page.GetByLabel("Root cause (if known)").FillAsync(rootCause);
        await Page.GetByLabel("Resolution description").FillAsync(description);
        await ResolveButton.ClickAsync();
    }

    public Task ClickResolveAsync() => ResolveButton.ClickAsync();   // for the empty-form validation tests

    public async Task MarkWaitingForUserAsync(string? explanation = null)
    {
        if (explanation is not null)
            await Page.GetByLabel("What do you need from the requester? (optional)").FillAsync(explanation);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Mark as Waiting for User" }).ClickAsync();
    }

    public async Task DeleteAsync()
    {
        Page.Dialog += async (_, dialog) => await dialog.AcceptAsync();
        await DeleteButton.ClickAsync();
    }
}