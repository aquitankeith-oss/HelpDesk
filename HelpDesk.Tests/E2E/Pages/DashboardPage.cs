namespace HelpDesk.Tests.E2E.Pages;

public class DashboardPage : BasePage
{
    public DashboardPage(IPage page) : base(page) { }

    public ILocator Title => Page.Locator("#dashboard-title");
    public ILocator QuickSubmit => Page.Locator("#quick-submit");
    public ILocator NoTicketsYet => Page.Locator("#no-tickets-yet");
    public ILocator AttentionList => Page.Locator("#attention-list");

    public ILocator Stat(string name) => Page.Locator($"#stat-{name}");   // "total", "open", "queue", "mine"...

    public async Task<int> StatValueAsync(string name) =>
        int.Parse((await Stat(name).InnerTextAsync()).Trim());

    public Task OpenEmployeeAsync() => GotoAsync("/Dashboard");
    public Task OpenTechnicianAsync() => GotoAsync("/Staff/Dashboard");
}