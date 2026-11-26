namespace HelpDesk.Tests.E2E.Tests.Staff;

[TestFixture]
[Category("staff")]
public class TechnicianModuleTests : BaseTest
{
    [Test]
    [Description("TC-TECH-01: technicians land on their own dashboard")]
    public async Task Technician_LandsOnDashboardAfterLogin()
    {
        await LoginAndWaitAsync(TestConfig.TechnicianEmail);

        await Expect(Page).ToHaveURLAsync(new Regex("/Staff/Dashboard"));
        await Expect(DashboardPage.Title).ToHaveTextAsync("Technician dashboard");
    }

    [Test]
    [Description("TC-TECH-02: dashboard counts follow a ticket from the queue to resolution")]
    public async Task Dashboard_CountsFollowTheWorkflow()
    {
        var tech = await OpenLoggedInPageAsync(TestConfig.TechnicianEmail);
        var dash = new DashboardPage(tech);
        var staff = new StaffTicketPage(tech);

        await dash.OpenTechnicianAsync();
        var queue0 = await dash.StatValueAsync("queue");
        var mine0 = await dash.StatValueAsync("mine");
        var progress0 = await dash.StatValueAsync("inprogress");
        var resolved0 = await dash.StatValueAsync("resolved");

        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("DashFlow"));

        await tech.ReloadAsync();
        Assert.That(await dash.StatValueAsync("queue"), Is.EqualTo(queue0 + 1));

        await staff.NavigateAsync(id);
        await staff.ClaimAsync();
        await Expect(staff.Status).ToHaveTextAsync("In Progress");

        await dash.OpenTechnicianAsync();
        Assert.That(await dash.StatValueAsync("queue"), Is.EqualTo(queue0));
        Assert.That(await dash.StatValueAsync("mine"), Is.EqualTo(mine0 + 1));
        Assert.That(await dash.StatValueAsync("inprogress"), Is.EqualTo(progress0 + 1));

        await staff.NavigateAsync(id);
        await ResolveTicketAsTechAsync(tech, "Restarted the service and confirmed it works.");

        await dash.OpenTechnicianAsync();
        Assert.That(await dash.StatValueAsync("inprogress"), Is.EqualTo(progress0));
        Assert.That(await dash.StatValueAsync("resolved"), Is.EqualTo(resolved0 + 1));
    }

    [Test]
    [Description("TC-TECH-03: the resolution record is structured, and the steps stay internal")]
    public async Task ResolutionRecord_IsStructured_AndStepsStayInternal()
    {
        var token = TestData.Token(6);
        var steps = $"Ran diagnostics {token} and inspected the cabling.";
        var rootCause = $"Failed patch cable {token}";
        var description = $"Replaced the cable {token} and tested the link.";

        await RegisterNewEmployeeAsync(Page);
        var id = await SubmitTicketAsync(Page, UniqueTitle("Record"));

        var tech = await ClaimTicketAsTechAsync(id);
        var staff = new StaffTicketPage(tech);
        await ResolveTicketAsTechAsync(tech, description, rootCause, steps);

        await Expect(staff.ResolutionRecord).ToContainTextAsync(description);
        await Expect(staff.ResolutionRecord).ToContainTextAsync(steps);
        await Expect(staff.ResolutionRecord).ToContainTextAsync(rootCause);
        await Expect(staff.ResolutionRecord).ToContainTextAsync(TestConfig.TechnicianName);

        await TicketDetailsPage.NavigateAsync(id);
        await Expect(TicketDetailsPage.ResolutionPanel).ToContainTextAsync(description);
        await Expect(TicketDetailsPage.ResolutionPanel).ToContainTextAsync(rootCause);
        await Expect(Page.Locator("body")).Not.ToContainTextAsync(steps);
    }

    [Test]
    [Description("TC-TECH-04: the resolution form validates required fields")]
    public async Task Resolve_WithEmptyForm_ShowsValidationMessages()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("Empty"));
        var tech = await ClaimTicketAsTechAsync(id);
        var staff = new StaffTicketPage(tech);

        await staff.ClickResolveAsync();

        await Expect(tech.GetByText("Please record the troubleshooting steps you took.")).ToBeVisibleAsync();
        await Expect(tech.GetByText("Please describe how the problem was resolved.")).ToBeVisibleAsync();
        await Expect(staff.Status).ToHaveTextAsync("In Progress");
    }

    [Test]
    [Description("TC-TECH-05: a status change carries an optional explanation that the requester can read")]
    public async Task WaitingForUser_ExplanationIsVisibleToRequester()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("Explain"));
        var tech = await ClaimTicketAsTechAsync(id);
        var staff = new StaffTicketPage(tech);

        var explanation = $"Please send the device model {TestData.Token(6)}.";
        await staff.MarkWaitingForUserAsync(explanation);
        await Expect(staff.Status).ToHaveTextAsync("Waiting for User");

        await TicketDetailsPage.NavigateAsync(id);
        await Expect(TicketDetailsPage.Timeline).ToContainTextAsync(explanation);
    }

    [Test]
    [Description("TC-TECH-06: another technician cannot open a ticket someone else is working on")]
    public async Task Technician_CannotOpenAnotherTechniciansTicket()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("NotYours"));
        await ClaimTicketAsTechAsync(id);

        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        var secondEmail = UniqueEmail("tech2");
        await CreateUserAsync(admin, secondEmail, "Technician", "IT Support", "Second Technician");
        var second = await OpenLoggedInPageAsync(secondEmail, TestConfig.TempPassword);

        var response = await new StaffTicketPage(second).NavigateAsync(id);

        Assert.That(response!.Status, Is.EqualTo(404));
    }

    [Test]
    [Description("TC-TECH-07: the queue can be sorted by date and priority")]
    public async Task QueueList_CanBeSortedByDateAndPriority()
    {
        var token = TestData.Token();
        var lowTitle = $"{token}-low";
        var critTitle = $"{token}-crit";

        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await SubmitTicketAsync(Page, lowTitle, priority: "Low");
        await SubmitTicketAsync(Page, critTitle, priority: "Critical");

        var tech = await OpenLoggedInPageAsync(TestConfig.TechnicianEmail);
        var list = new TicketListPage(tech);
        await list.OpenStaffQueueAsync();
        await list.SearchAsync(token);

        // Default order is most urgent first.
        await Expect(list.FirstRow).ToContainTextAsync(critTitle);

        await list.SortByAsync("Oldest first");
        await Expect(list.FirstRow).ToContainTextAsync(lowTitle);

        await list.SortByAsync("Priority (most urgent first)");
        await Expect(list.FirstRow).ToContainTextAsync(critTitle);
    }

    [Test]
    [Description("TC-TECH-08: technicians do not get administrator controls")]
    public async Task Technician_DoesNotSeeAdministratorControls()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("NoAdmin"));
        var staff = new StaffTicketPage(await ClaimTicketAsTechAsync(id));

        await Expect(staff.AssignButton).ToHaveCountAsync(0);
        await Expect(staff.DeleteButton).ToHaveCountAsync(0);
        await Expect(staff.CloseButton).ToHaveCountAsync(0);
    }
}