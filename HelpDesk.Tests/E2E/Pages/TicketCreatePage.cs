namespace HelpDesk.Tests.E2E.Pages;

public class TicketCreatePage : BasePage
{
    public TicketCreatePage(IPage page) : base(page) { }

    public Task NavigateAsync() => GotoAsync("/Tickets/Create");

    public Task ClickSubmitAsync() =>
        Page.GetByRole(AriaRole.Button, new() { Name = "Submit ticket" }).ClickAsync();

    // Submits through the real form and returns the new ticket's ID.
    public async Task<int> SubmitAsync(
        string title, string category = "Hardware", string priority = "Medium")
    {
        await NavigateAsync();
        await Page.GetByLabel("Title", new() { Exact = true }).FillAsync(title);
        await Page.GetByLabel("Category", new() { Exact = true })
            .SelectOptionAsync(new SelectOptionValue { Label = category });
        await Page.GetByLabel("Priority", new() { Exact = true })
            .SelectOptionAsync(new SelectOptionValue { Label = priority });
        await Page.GetByLabel("Describe the problem")
            .FillAsync("Automated test: the device does not respond as expected.");
        await ClickSubmitAsync();

        await Page.WaitForURLAsync(new Regex(@"/Tickets/Details/\d+"));
        return int.Parse(Regex.Match(Page.Url, @"/Tickets/Details/(\d+)").Groups[1].Value);
    }
}