namespace HelpDesk.Tests.E2E.Tests.Tickets;

[TestFixture]
[Category("tickets")]
public class TicketTests : BaseTest
{
    [Test]
    [Description("TC-TKT-01: an employee can submit a ticket")]
    public async Task Employee_CanSubmitTicket()
    {
        var title = UniqueTitle("Create");
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await TicketCreatePage.SubmitAsync(title);

        await Expect(TicketDetailsPage.Title).ToHaveTextAsync(title);
        await Expect(TicketDetailsPage.Status).ToHaveTextAsync("New");
    }

    [Test]
    [Description("TC-TKT-02: an empty ticket form shows validation messages")]
    public async Task CreateTicket_WithEmptyForm_ShowsValidationMessages()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await TicketCreatePage.NavigateAsync();
        await TicketCreatePage.ClickSubmitAsync();

        await Expect(Page.GetByText("Please enter a title.")).ToBeVisibleAsync();
        await Expect(Page.GetByText("Please select a category.")).ToBeVisibleAsync();
        await Expect(Page.GetByText("Please describe the problem.")).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-TKT-03: AJAX search filters the list without reloading the page")]
    public async Task TicketSearch_FiltersListWithoutPageReload()
    {
        var alpha = UniqueTitle("Alpha");
        var beta = UniqueTitle("Beta");
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await TicketCreatePage.SubmitAsync(alpha);
        await TicketCreatePage.SubmitAsync(beta);

        await TicketListPage.OpenMyTicketsAsync();
        await Page.EvaluateAsync("window.__ajaxMarker = 'still-here'");
        await TicketListPage.SearchAsync(alpha);

        await Expect(TicketListPage.Table).ToContainTextAsync(alpha);
        await Expect(TicketListPage.Table).Not.ToContainTextAsync(beta);

        // If the page had fully reloaded, this marker would be gone.
        var marker = await Page.EvaluateAsync<string>("window.__ajaxMarker");
        Assert.That(marker, Is.EqualTo("still-here"));
    }

    [Test]
    [Description("TC-TKT-04: an employee cannot open another employee's ticket")]
    public async Task Employee_CannotViewAnotherEmployeesTicket()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var ticketId = await TicketCreatePage.SubmitAsync(UniqueTitle("Private"));

        var other = await OpenLoggedInPageAsync(TestConfig.Employee2Email);
        var response = await new TicketDetailsPage(other).NavigateAsync(ticketId);

        Assert.That(response!.Status, Is.EqualTo(404));
    }

    [Test]
    [Description("TC-TKT-05: an employee can add a comment to their own ticket")]
    public async Task Employee_CanAddCommentToOwnTicket()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await TicketCreatePage.SubmitAsync(UniqueTitle("Comment"));

        var comment = $"Extra detail {TestData.Token(6)}";
        await TicketDetailsPage.AddCommentAsync(comment);

        await Expect(TicketDetailsPage.Timeline).ToContainTextAsync(comment);
    }

    [Test]
    [Description("TC-TKT-06: an employee can edit a new ticket")]
    public async Task Employee_CanEditNewTicket()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await TicketCreatePage.SubmitAsync(UniqueTitle("Before"));

        var newTitle = UniqueTitle("After");
        await TicketDetailsPage.EditTitleAsync(newTitle);

        await Expect(TicketDetailsPage.Title).ToHaveTextAsync(newTitle);
    }

    [Test]
    [Description("TC-TKT-07: an employee can cancel a new ticket")]
    public async Task Employee_CanCancelNewTicket()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await TicketCreatePage.SubmitAsync(UniqueTitle("Cancel"));

        await TicketDetailsPage.CancelTicketAsync();

        await Expect(TicketDetailsPage.Status).ToHaveTextAsync("Cancelled");
        await Expect(TicketDetailsPage.EditLink).ToHaveCountAsync(0);
    }

    [Test]
    [Description("TC-TKT-08: login is required for the ticket list")]
    public async Task AnonymousUser_IsRedirectedFromTicketList()
    {
        await TicketListPage.OpenMyTicketsAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("Account/Login"));
    }
}