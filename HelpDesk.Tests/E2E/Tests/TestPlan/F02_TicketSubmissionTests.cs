namespace HelpDesk.Tests.E2E.Tests.TestPlan;

[TestFixture]
[Category("F-02")]
public class F02_TicketSubmissionTests : BaseTest
{
    [Test]
    [Description("TC-05: Submit a ticket with valid details.")]
    public async Task TC05_Submit_WithValidDetails_CreatesNewTicket()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Printer jam");

        await TicketCreatePage.NavigateAsync();
        await TicketCreatePage.FillAsync(title, "Hardware", "Medium", "The printer on floor 2 jams on every page.");
        await TicketCreatePage.ClickSubmitAsync();

        await Expect(Page).ToHaveURLAsync(new Regex(@"/Tickets/Details/\d+"));
        await Expect(TicketDetailsPage.Status).ToHaveTextAsync("New");
    }

    [Test]
    [Description("TC-06: Reject a ticket with no title.")]
    public async Task TC06_Submit_WithoutTitle_IsRejected()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await TicketCreatePage.NavigateAsync();
        await TicketCreatePage.FillAsync("", "Hardware", "Medium", "The monitor flickers constantly.");
        await TicketCreatePage.ClickSubmitAsync();

        await Expect(TicketCreatePage.TitleRequiredError).ToBeVisibleAsync();
        await Expect(TicketCreatePage.FormHeading).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-07: Reject a ticket with no category selected.")]
    public async Task TC07_Submit_WithoutCategory_IsRejected()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await TicketCreatePage.NavigateAsync();
        await TicketCreatePage.FillAsync(UniqueTitle("No category"), "Select a category", "Medium", "The category was left unselected.");
        await TicketCreatePage.ClickSubmitAsync();

        await Expect(TicketCreatePage.CategoryRequiredError).ToBeVisibleAsync();
        await Expect(TicketCreatePage.FormHeading).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-08: Keep tickets private to their requester.")]
    public async Task TC08_Ticket_IsPrivateToItsRequester()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Private ticket");
        var id = await TicketCreatePage.SubmitAsync(title, "Hardware", "Medium", "Private ticket visibility check.");

        var employeeTwo = await OpenLoggedInPageAsync(TestConfig.Employee2Email);
        var response = await new TicketDetailsPage(employeeTwo).NavigateAsync(id);

        Assert.That(response, Is.Not.Null);
        Assert.That(response!.Status, Is.EqualTo(404));
        await Expect(employeeTwo.Locator("body")).Not.ToContainTextAsync(title);
    }
}
