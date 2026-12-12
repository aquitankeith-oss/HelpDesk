namespace HelpDesk.Tests.E2E.Tests.TestPlan;

[TestFixture]
[Category("F-02")]
public class F02_TicketSubmissionTests : BaseTest
{
    [Test]
    [Description("TC-06: Submit a ticket with valid details.")]
    public async Task TC06_Submit_WithValidDetails_CreatesNewTicket()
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
    [Description("TC-07: Reject a ticket with no title.")]
    public async Task TC07_Submit_WithoutTitle_IsRejected()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await TicketCreatePage.NavigateAsync();
        await TicketCreatePage.FillAsync("", "Hardware", "Medium", "The monitor flickers constantly.");
        await TicketCreatePage.ClickSubmitAsync();

        await Expect(TicketCreatePage.TitleRequiredError).ToBeVisibleAsync();
        await Expect(TicketCreatePage.FormHeading).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-08: Reject a ticket with no category selected.")]
    public async Task TC08_Submit_WithoutCategory_IsRejected()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await TicketCreatePage.NavigateAsync();
        await TicketCreatePage.FillAsync(UniqueTitle("No category"), "Select a category", "Medium", "The category was left unselected.");
        await TicketCreatePage.ClickSubmitAsync();

        await Expect(TicketCreatePage.CategoryRequiredError).ToBeVisibleAsync();
        await Expect(TicketCreatePage.FormHeading).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-09: Keep tickets private to their requester.")]
    public async Task TC09_Ticket_IsPrivateToItsRequester()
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

    [Test]
    [Description("TC-10: Reject a title with only four characters.")]
    public async Task TC10_Submit_WithFourCharacterTitle_IsRejected()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await TicketCreatePage.NavigateAsync();
        await TicketCreatePage.FillAsync("Help", "Hardware", "Medium", "The keyboard does not respond.");
        await TicketCreatePage.ClickSubmitAsync();

        await Expect(TicketCreatePage.TitleLengthError).ToBeVisibleAsync();
        await Expect(TicketCreatePage.FormHeading).ToBeVisibleAsync();
        await Expect(Page).ToHaveURLAsync(new Regex(@"/Tickets/Create"));
    }
    [Test]
    public async Task Technician_CanSubmitButCannotHandleOwnTicket()
    {
        await LoginAndWaitAsync(TestConfig.TechnicianEmail);
        var title = UniqueTitle("Technician request");
        var id = await TicketCreatePage.SubmitAsync(title, "Hardware", "Medium", "Personal technician support request.");
        await Expect(TicketDetailsPage.Status).ToHaveTextAsync("New");
        var response = await Page.GotoAsync($"{TestConfig.BaseUrl}/Staff/Details/{id}");
        Assert.That(response, Is.Not.Null);
        Assert.That(response!.Status, Is.EqualTo(404));
        await Page.GotoAsync($"{TestConfig.BaseUrl}/Tickets/Details/{id}");
        await Expect(TicketDetailsPage.Status).ToHaveTextAsync("New");
    }

    [TestCase(TestConfig.AdminEmail)]
    public async Task Administrator_CannotOpenTicketCreation(string email)
    {
        await LoginAndWaitAsync(email);
        await Page.GotoAsync($"{TestConfig.BaseUrl}/Tickets/Create");
        await Expect(Page).ToHaveURLAsync(new Regex("AccessDenied"));
    }
}
