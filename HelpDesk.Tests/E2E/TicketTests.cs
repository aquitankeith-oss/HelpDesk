using System.Text.RegularExpressions;
using Microsoft.Playwright;
using NUnit.Framework;

namespace HelpDesk.Tests.E2E;

[TestFixture]
public class TicketTests : E2ETestBase
{
    private static string UniqueTitle(string prefix) =>
        $"{prefix} {Guid.NewGuid().ToString("N")[..8]}";

    // Submits a ticket through the real form and returns its ID from the details URL.
    private static async Task<int> SubmitTicketAsync(
        IPage page, string title, string category = "Hardware", string priority = "Medium")
    {
        await page.GotoAsync($"{BaseUrl}/Tickets/Create");
        await page.GetByLabel("Title", new() { Exact = true }).FillAsync(title);
        await page.GetByLabel("Category", new() { Exact = true })
            .SelectOptionAsync(new SelectOptionValue { Label = category });
        await page.GetByLabel("Priority", new() { Exact = true })
            .SelectOptionAsync(new SelectOptionValue { Label = priority });
        await page.GetByLabel("Describe the problem")
            .FillAsync("Automated test: the device does not respond as expected.");
        await page.GetByRole(AriaRole.Button, new() { Name = "Submit ticket" }).ClickAsync();

        await page.WaitForURLAsync(new Regex(@"/Tickets/Details/\d+"));
        return int.Parse(Regex.Match(page.Url, @"/Tickets/Details/(\d+)").Groups[1].Value);
    }

    // TC-TKT-01: create a ticket
    [Test]
    public async Task Employee_CanSubmitTicket()
    {
        var title = UniqueTitle("Create");
        await LoginAndWaitAsync("emp1@helpdesk.local");
        await SubmitTicketAsync(Page, title);

        await Expect(Page.Locator("#ticket-title")).ToHaveTextAsync(title);
        await Expect(Page.Locator("#ticket-status")).ToHaveTextAsync("New");
    }

    // TC-TKT-02: form validation on an empty submission
    [Test]
    public async Task CreateTicket_WithEmptyForm_ShowsValidationMessages()
    {
        await LoginAndWaitAsync("emp1@helpdesk.local");
        await Page.GotoAsync($"{BaseUrl}/Tickets/Create");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Submit ticket" }).ClickAsync();

        await Expect(Page.GetByText("Please enter a title.")).ToBeVisibleAsync();
        await Expect(Page.GetByText("Please select a category.")).ToBeVisibleAsync();
        await Expect(Page.GetByText("Please describe the problem.")).ToBeVisibleAsync();
    }

    // TC-TKT-03: AJAX search filters the list without reloading the page
    [Test]
    public async Task TicketSearch_FiltersListWithoutPageReload()
    {
        var alpha = UniqueTitle("Alpha");
        var beta = UniqueTitle("Beta");

        await LoginAndWaitAsync("emp1@helpdesk.local");
        await SubmitTicketAsync(Page, alpha);
        await SubmitTicketAsync(Page, beta);

        await Page.GotoAsync($"{BaseUrl}/Tickets");
        await Page.EvaluateAsync("window.__ajaxMarker = 'still-here'");

        await Page.GetByLabel("Search", new() { Exact = true }).FillAsync(alpha);

        await Expect(Page.Locator("#ticket-table")).ToContainTextAsync(alpha);
        await Expect(Page.Locator("#ticket-table")).Not.ToContainTextAsync(beta);

        // If the page had fully reloaded, this marker would be gone.
        var marker = await Page.EvaluateAsync<string>("window.__ajaxMarker");
        Assert.That(marker, Is.EqualTo("still-here"));
    }

    // TC-TKT-04: an employee cannot open another employee's ticket
    [Test]
    public async Task Employee_CannotViewAnotherEmployeesTicket()
    {
        await LoginAndWaitAsync("emp1@helpdesk.local");
        var ticketId = await SubmitTicketAsync(Page, UniqueTitle("Private"));

        await using var otherContext = await Browser.NewContextAsync(new() { IgnoreHTTPSErrors = true });
        var otherPage = await otherContext.NewPageAsync();
        await LoginAsync(otherPage, "emp2@helpdesk.local");
        await Expect(otherPage.GetByRole(AriaRole.Button, new() { Name = "Log out" })).ToBeVisibleAsync();

        var response = await otherPage.GotoAsync($"{BaseUrl}/Tickets/Details/{ticketId}");

        Assert.That(response!.Status, Is.EqualTo(404));
    }

    // TC-TKT-05: add a comment
    [Test]
    public async Task Employee_CanAddCommentToOwnTicket()
    {
        await LoginAndWaitAsync("emp1@helpdesk.local");
        await SubmitTicketAsync(Page, UniqueTitle("Comment"));

        var comment = $"Extra detail {Guid.NewGuid().ToString("N")[..6]}";
        await Page.GetByLabel("Add a comment").FillAsync(comment);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Post comment" }).ClickAsync();

        await Expect(Page.Locator("#timeline")).ToContainTextAsync(comment);
    }

    // TC-TKT-06: edit a ticket
    [Test]
    public async Task Employee_CanEditNewTicket()
    {
        await LoginAndWaitAsync("emp1@helpdesk.local");
        await SubmitTicketAsync(Page, UniqueTitle("Before"));

        var newTitle = UniqueTitle("After");
        await Page.GetByRole(AriaRole.Link, new() { Name = "Edit", Exact = true }).ClickAsync();
        await Page.GetByLabel("Title", new() { Exact = true }).FillAsync(newTitle);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Save changes" }).ClickAsync();

        await Expect(Page.Locator("#ticket-title")).ToHaveTextAsync(newTitle);
    }

    // TC-TKT-07: cancel a ticket
    [Test]
    public async Task Employee_CanCancelNewTicket()
    {
        await LoginAndWaitAsync("emp1@helpdesk.local");
        await SubmitTicketAsync(Page, UniqueTitle("Cancel"));

        Page.Dialog += async (_, dialog) => await dialog.AcceptAsync(); // the confirm() prompt
        await Page.GetByRole(AriaRole.Button, new() { Name = "Cancel ticket" }).ClickAsync();

        await Expect(Page.Locator("#ticket-status")).ToHaveTextAsync("Cancelled");
        await Expect(Page.GetByRole(AriaRole.Link, new() { Name = "Edit", Exact = true })).ToHaveCountAsync(0);
    }

    // TC-TKT-08: login required
    [Test]
    public async Task AnonymousUser_IsRedirectedFromTicketList()
    {
        await Page.GotoAsync($"{BaseUrl}/Tickets");

        await Expect(Page).ToHaveURLAsync(new Regex("Account/Login"));
    }
}