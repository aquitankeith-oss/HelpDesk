namespace HelpDesk.Tests.E2E.Pages;

public class TicketListPage : BasePage
{
    public TicketListPage(IPage page) : base(page) { }

    public ILocator Table => Page.Locator("#ticket-table");
    public ILocator FirstRow => Page.Locator("#ticket-table tbody tr").First;
    public ILocator Rows => Page.Locator("#ticket-table tbody tr");

    public ILocator RowForTitle(string title) =>
        Page.Locator("#ticket-table tbody tr", new() { HasText = title });

    public async Task<int> CountAsync()
    {
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
        return await Rows.CountAsync();
    }

    public Task OpenMyTicketsAsync() => GotoAsync("/Tickets");

    public async Task AssertTicketRowAsync(string ticketNumber, string title)
    {
        var row = RowForTitle(title);
        await Assertions.Expect(row).ToContainTextAsync(ticketNumber);
        await Assertions.Expect(row).ToContainTextAsync(title);
        await Assertions.Expect(row).ToContainTextAsync("New");
        await Assertions.Expect(row).ToContainTextAsync("Not yet assigned");
    }

    public async Task AssertTicketAbsentAsync(string title)
    {
        await Assertions.Expect(RowForTitle(title)).ToHaveCountAsync(0);
    }

    public Task OpenStaffQueueAsync() => GotoAsync("/Staff?View=Queue");
    public Task OpenStaffHomeAsync() => GotoAsync("/Staff");

    public Task SearchAsync(string text) =>
        Page.GetByLabel("Search", new() { Exact = true }).FillAsync(text);

    public Task SortByAsync(string optionLabel) =>
        Page.GetByLabel("Sort by").SelectOptionAsync(new SelectOptionValue { Label = optionLabel });
}