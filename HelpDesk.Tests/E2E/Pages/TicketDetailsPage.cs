namespace HelpDesk.Tests.E2E.Pages;

public class TicketDetailsPage : BasePage
{
    public TicketDetailsPage(IPage page) : base(page) { }

    public ILocator Title => Page.Locator("#ticket-title");
    public ILocator Status => Page.Locator("#ticket-status");
    public ILocator Timeline => Page.Locator("#timeline");
    public ILocator ResolutionPanel => Page.Locator("#resolution-panel");
    public ILocator EditLink => Page.GetByRole(AriaRole.Link, new() { Name = "Edit", Exact = true });
    public ILocator ResolveButton => Page.GetByRole(AriaRole.Button, new() { Name = "Resolve ticket" });

    public Task<IResponse?> NavigateAsync(int id) => GotoAsync($"/Tickets/Details/{id}");
    public Task<IResponse?> NavigateToEditAsync(int id) => GotoAsync($"/Tickets/Edit/{id}");

    public async Task AddCommentAsync(string comment)
    {
        await Page.GetByLabel("Add a comment").FillAsync(comment);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Post comment" }).ClickAsync();
    }

    public async Task EditTitleAsync(string newTitle)
    {
        await EditLink.ClickAsync();
        await Page.GetByLabel("Title", new() { Exact = true }).FillAsync(newTitle);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Save changes" }).ClickAsync();
    }

    public async Task CancelTicketAsync()
    {
        Page.Dialog += async (_, dialog) => await dialog.AcceptAsync();   // the confirm() prompt
        await Page.GetByRole(AriaRole.Button, new() { Name = "Cancel ticket" }).ClickAsync();
    }

    public Task ConfirmFixedAsync() =>
        Page.GetByRole(AriaRole.Button, new() { Name = "Yes, it is fixed" }).ClickAsync();

    public async Task ReopenAsync(string reason)
    {
        await Page.GetByLabel("What is still wrong?").FillAsync(reason);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Reopen ticket" }).ClickAsync();
    }
}