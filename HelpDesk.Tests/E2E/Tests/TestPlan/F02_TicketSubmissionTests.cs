namespace HelpDesk.Tests.E2E.Tests.TestPlan;

[TestFixture]
[Category("F-02")]
public class F02_TicketSubmissionTests : BaseTest
{
    [Test]
    [Description("TC-11: Submit a ticket with valid information.")]
    public async Task TC11_Submit_WithValidDetails_CreatesNewTicket()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Printer jam");
        const string description = "Automated test: the printer on floor 2 jams on every page.";

        await TicketCreatePage.NavigateAsync();
        await Expect(TicketCreatePage.FormHeading).ToBeVisibleAsync();

        await TicketCreatePage.FillAsync(title, "Hardware", "Medium", description);
        await TicketCreatePage.ClickSubmitAsync();

        await Expect(Page).ToHaveURLAsync(new Regex(@"/Tickets/Details/\d+"));
        await Expect(TicketDetailsPage.SuccessMessage).ToContainTextAsync("was submitted. IT will review it shortly.");
        await Expect(TicketDetailsPage.Status).ToHaveTextAsync("New");
    }

    [Test]
    [Description("TC-12: Submit a ticket without a title.")]
    public async Task TC12_Submit_WithoutTitle_IsRejected()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await TicketListPage.OpenMyTicketsAsync();
        var countBefore = await TicketListPage.CountAsync();

        await TicketCreatePage.NavigateAsync();
        await TicketCreatePage.FillAsync("", "Hardware", "Medium", "Automated test: the monitor flickers constantly.");
        await Expect(TicketCreatePage.Title).ToHaveValueAsync("");
        await TicketCreatePage.ClickSubmitAsync();

        await Expect(TicketCreatePage.TitleRequiredError).ToBeVisibleAsync();
        await Expect(TicketCreatePage.FormHeading).ToBeVisibleAsync();

        await TicketListPage.OpenMyTicketsAsync();
        Assert.That(await TicketListPage.CountAsync(), Is.EqualTo(countBefore));
    }

    [Test]
    [Description("TC-13: Submit a ticket with a 4-character title (one below the minimum).")]
    public async Task TC13_Submit_WithFourCharacterTitle_IsRejected()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await TicketListPage.OpenMyTicketsAsync();
        var countBefore = await TicketListPage.CountAsync();

        await TicketCreatePage.NavigateAsync();
        await TicketCreatePage.FillAsync("Help", "Hardware", "Medium", "Automated test: the keyboard does not respond.");
        await Expect(TicketCreatePage.Title).ToHaveValueAsync("Help");
        await TicketCreatePage.ClickSubmitAsync();

        await Expect(TicketCreatePage.TitleLengthError).ToBeVisibleAsync();
        await Expect(TicketCreatePage.FormHeading).ToBeVisibleAsync();

        await TicketListPage.OpenMyTicketsAsync();
        Assert.That(await TicketListPage.CountAsync(), Is.EqualTo(countBefore));
    }

    [Test]
    [Description("TC-14: Submit a ticket with a 5-character title (the minimum).")]
    public async Task TC14_Submit_WithFiveCharacterTitle_IsAccepted()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await TicketCreatePage.NavigateAsync();
        await TicketCreatePage.FillAsync("Print", "Hardware", "Low", "Automated test: the printer is out of toner.");
        await Expect(TicketCreatePage.Title).ToHaveValueAsync("Print");
        await TicketCreatePage.ClickSubmitAsync();

        await Expect(Page).ToHaveURLAsync(new Regex(@"/Tickets/Details/\d+"));
        await Expect(TicketDetailsPage.Title).ToHaveTextAsync("Print");
    }

    [Test]
    [Description("TC-15: Submit a ticket with a 150-character title (the maximum).")]
    public async Task TC15_Submit_With150CharacterTitle_IsAccepted()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = new string('A', 150);

        await TicketCreatePage.NavigateAsync();
        await TicketCreatePage.FillAsync(title, "Software", "Low", "Automated test: boundary check on the title length.");
        await Expect(TicketCreatePage.Title).ToHaveValueAsync(title);
        await TicketCreatePage.ClickSubmitAsync();

        await Expect(Page).ToHaveURLAsync(new Regex(@"/Tickets/Details/\d+"));
        await Expect(TicketDetailsPage.Title).ToHaveTextAsync(title);
    }

    [Test]
    [Description("TC-16: Submit a ticket with a 9-character description (one below the minimum).")]
    public async Task TC16_Submit_WithNineCharacterDescription_IsRejected()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Short description");
        await TicketListPage.OpenMyTicketsAsync();
        var countBefore = await TicketListPage.CountAsync();

        await TicketCreatePage.NavigateAsync();
        await TicketCreatePage.FillAsync(title, "Hardware", "Medium", "123456789");
        await Expect(TicketCreatePage.Description).ToHaveValueAsync("123456789");
        await TicketCreatePage.ClickSubmitAsync();

        await Expect(TicketCreatePage.DescriptionLengthError).ToBeVisibleAsync();
        await Expect(TicketCreatePage.FormHeading).ToBeVisibleAsync();

        await TicketListPage.OpenMyTicketsAsync();
        Assert.That(await TicketListPage.CountAsync(), Is.EqualTo(countBefore));
    }

    [Test]
    [Description("TC-17: Submit a ticket without selecting a category.")]
    public async Task TC17_Submit_WithoutCategory_IsRejected()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("No category");
        await TicketListPage.OpenMyTicketsAsync();
        var countBefore = await TicketListPage.CountAsync();

        await TicketCreatePage.NavigateAsync();
        await TicketCreatePage.FillAsync(title, "Select a category", "Medium", "Automated test: the category was left unselected.");
        await Expect(TicketCreatePage.Category).ToHaveValueAsync("0");
        await TicketCreatePage.ClickSubmitAsync();

        await Expect(TicketCreatePage.CategoryRequiredError).ToBeVisibleAsync();
        await Expect(TicketCreatePage.FormHeading).ToBeVisibleAsync();

        await TicketListPage.OpenMyTicketsAsync();
        Assert.That(await TicketListPage.CountAsync(), Is.EqualTo(countBefore));
    }

    [Test]
    [Description("TC-18: Verify the displayed ticket data against the submitted data.")]
    public async Task TC18_Submit_DisplaysSubmittedDetailsAccurately()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("VPN failure");
        const string description = "Cannot start the VPN client after the update. Error code 809.";

        await TicketCreatePage.NavigateAsync();
        await TicketCreatePage.FillAsync(title, "Software", "High", description);
        await TicketCreatePage.ClickSubmitAsync();

        await Expect(Page).ToHaveURLAsync(new Regex(@"/Tickets/Details/\d+"));
        await TicketDetailsPage.AssertDetailsAsync(title, description, "Software", "High", "New");
        await TicketDetailsPage.AssertUnassignedAsync();
    }

    [Test]
    [Description("TC-19: Find a newly submitted ticket in My Tickets.")]
    public async Task TC19_Submit_NewTicketAppearsInMyTickets()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Listed ticket");

        await TicketCreatePage.NavigateAsync();
        await TicketCreatePage.FillAsync(title, "Email", "Medium", "Automated test: Outlook does not open.");
        await TicketCreatePage.ClickSubmitAsync();

        await Expect(Page).ToHaveURLAsync(new Regex(@"/Tickets/Details/(\d+)"));
        var id = int.Parse(Regex.Match(Page.Url, @"/Tickets/Details/(\d+)").Groups[1].Value);
        var number = await TicketDetailsPage.Number.InnerTextAsync();
        Assert.That(number, Is.EqualTo($"HD-{id:D6}"));

        await TicketListPage.OpenMyTicketsAsync();
        await Expect(TicketListPage.Table).ToBeVisibleAsync();
        await TicketListPage.AssertTicketRowAsync(number, title);
    }

    [Test]
    [Description("TC-20: Another employee tries to open a ticket they did not submit.")]
    public async Task TC20_Ticket_IsPrivateToItsRequester()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Private ticket");
        var id = await TicketCreatePage.SubmitAsync(title, "Hardware", "Medium",
            "Automated test: private ticket visibility check.");

        var employeeTwo = await OpenLoggedInPageAsync(TestConfig.Employee2Email);
        var details = new TicketDetailsPage(employeeTwo);
        var response = await details.NavigateAsync(id);

        Assert.That(response, Is.Not.Null);
        Assert.That(response!.Status, Is.EqualTo(404));
        await Expect(employeeTwo.Locator("body")).Not.ToContainTextAsync(title);

        var list = new TicketListPage(employeeTwo);
        await list.OpenMyTicketsAsync();
        await Expect(list.Table).Not.ToBeVisibleAsync();
        await list.AssertTicketAbsentAsync(title);
    }
}
