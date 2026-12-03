namespace HelpDesk.Tests.E2E.Pages;

public class TicketDetailsPage : BasePage
{
    public TicketDetailsPage(IPage page) : base(page) { }

    public ILocator Title => Page.Locator("#ticket-title");
    public ILocator Status => Page.Locator("#ticket-status");
    public ILocator Number => Page.Locator("#ticket-number");
    public ILocator Description => Page.Locator("#ticket-description");
    public ILocator Priority => Page.Locator("dt", new() { HasText = "Priority" }).Locator("+ dd");
    public ILocator Category => Page.Locator("dt", new() { HasText = "Category" }).Locator("+ dd");
    public ILocator AssignedTo => Page.Locator("dt", new() { HasText = "Assigned to" }).Locator("+ dd");
    public new ILocator SuccessMessage => Page.Locator("#status-success");
    public ILocator FormHeading => Page.GetByRole(AriaRole.Heading, new() { Name = "Submit a new ticket", Exact = true });
    public ILocator CancelButton => Page.GetByRole(AriaRole.Button, new() { Name = "Cancel ticket", Exact = true });
    public ILocator CommentInput => Page.GetByLabel("Add a comment", new() { Exact = true });
    public ILocator PostCommentButton => Page.GetByRole(AriaRole.Button, new() { Name = "Post comment", Exact = true });
    public ILocator SaveChangesButton => Page.GetByRole(AriaRole.Button, new() { Name = "Save changes", Exact = true });
    public ILocator EditTitleInput => Page.GetByLabel("Title", new() { Exact = true });
    public ILocator EditDescriptionInput => Page.GetByLabel("Describe the problem", new() { Exact = true });
    public ILocator EditCategoryInput => Page.GetByLabel("Category", new() { Exact = true });
    public ILocator EditPriorityInput => Page.GetByLabel("Priority", new() { Exact = true });
    public new ILocator ErrorMessage => Page.Locator("#status-error");
    public ILocator TimelineEntries => Page.Locator("#timeline .timeline-entry");
    public ILocator CommentValidationError => Page.GetByText("Please enter a comment.", new() { Exact = true });
    public ILocator CommentInputValidation => Page.GetByLabel("Add a comment", new() { Exact = true });

    public async Task AssertEmptyCommentRejectedAsync()
    {
        await Assertions.Expect(CommentValidationError).ToBeVisibleAsync();
    }


    public async Task OpenEditAsync(int id)
    {
        await NavigateAsync(id);
        await EditLink.ClickAsync();
        await Assertions.Expect(Page).ToHaveURLAsync(new Regex($@"/Tickets/Edit/{id}"));
    }

    public async Task SaveEditAsync(string title, string description, string category, string priority)
    {
        await EditTitleInput.FillAsync(title);
        await EditDescriptionInput.FillAsync(description);
        await EditCategoryInput.SelectOptionAsync(new SelectOptionValue { Label = category });
        await EditPriorityInput.SelectOptionAsync(new SelectOptionValue { Label = priority });
        await SaveChangesButton.ClickAsync();
    }

    public async Task ChangePriorityAsync(string priority)
    {
        await EditPriorityInput.SelectOptionAsync(new SelectOptionValue { Label = priority });
        await SaveChangesButton.ClickAsync();
    }

    public async Task<int> TimelineEntryCountAsync() => await TimelineEntries.CountAsync();

    public async Task AssertDetailsAsync(string title, string description, string category, string priority, string status)
    {
        await Assertions.Expect(Title).ToHaveTextAsync(title);
        await Assertions.Expect(Description).ToHaveTextAsync(description);
        await Assertions.Expect(Category).ToHaveTextAsync(category);
        await Assertions.Expect(Priority).ToContainTextAsync(priority);
        await Assertions.Expect(Status).ToHaveTextAsync(status);
    }

    public async Task AssertUnassignedAsync()
    {
        await Assertions.Expect(AssignedTo).ToHaveTextAsync("Not yet assigned");
    }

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
        await CancelButton.ClickAsync();
    }

    public async Task SaveEditAsync(string title, string description)
    {
        await EditTitleInput.FillAsync(title);
        await EditDescriptionInput.FillAsync(description);
        await SaveChangesButton.ClickAsync();
    }


    public Task ConfirmFixedAsync() =>
        Page.GetByRole(AriaRole.Button, new() { Name = "Yes, it is fixed" }).ClickAsync();

    public async Task ReopenAsync(string reason)
    {
        await Page.GetByLabel("What is still wrong?").FillAsync(reason);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Reopen ticket" }).ClickAsync();
    }
}