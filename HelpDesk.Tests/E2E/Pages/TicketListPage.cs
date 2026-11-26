namespace HelpDesk.Tests.E2E.Pages;

public class TicketListPage : BasePage
{
    public TicketListPage(IPage page) : base(page) { }

    public ILocator Table => Page.Locator("#ticket-table");
    public ILocator FirstRow => Page.Locator("#ticket-table tbody tr").First;

    public Task OpenMyTicketsAsync() => GotoAsync("/Tickets");
    public Task OpenStaffQueueAsync() => GotoAsync("/Staff?View=Queue");
    public Task OpenStaffHomeAsync() => GotoAsync("/Staff");

    public Task SearchAsync(string text) =>
        Page.GetByLabel("Search", new() { Exact = true }).FillAsync(text);

    public Task SortByAsync(string optionLabel) =>
        Page.GetByLabel("Sort by").SelectOptionAsync(new SelectOptionValue { Label = optionLabel });
}