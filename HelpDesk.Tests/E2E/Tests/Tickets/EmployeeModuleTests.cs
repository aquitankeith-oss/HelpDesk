namespace HelpDesk.Tests.E2E.Tests.Tickets;

[TestFixture]
[Category("tickets")]
public class EmployeeModuleTests : BaseTest
{
    [Test]
    [Description("TC-EMP-01: employees land on their dashboard after logging in")]
    public async Task Employee_LandsOnDashboardAfterLogin()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);

        await Expect(Page).ToHaveURLAsync(new Regex("/Dashboard"));
        await Expect(DashboardPage.Title).ToContainTextAsync("Welcome back");
    }

    [Test]
    [Description("TC-EMP-02: the quick action opens the submit form")]
    public async Task Dashboard_QuickAction_OpensSubmitForm()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await DashboardPage.QuickSubmit.ClickAsync();

        await Expect(Page).ToHaveURLAsync(new Regex("/Tickets/Create"));
    }

    [Test]
    [Description("TC-EMP-03: a new employee sees an empty dashboard")]
    public async Task NewEmployee_SeesEmptyDashboard()
    {
        await RegisterNewEmployeeAsync(Page);

        await Expect(Page).ToHaveURLAsync(new Regex("/Dashboard"));
        await Expect(DashboardPage.Stat("total")).ToHaveTextAsync("0");
        await Expect(DashboardPage.Stat("open")).ToHaveTextAsync("0");
        await Expect(DashboardPage.NoTicketsYet).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-EMP-04: the dashboard shows only the signed-in employee's own tickets")]
    public async Task Dashboard_ShowsOnlyOwnTickets()
    {
        var title = UniqueTitle("OnlyMine");
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        await SubmitTicketAsync(Page, title);

        await LoginPage.LogoutButton.ClickAsync();
        await RegisterNewEmployeeAsync(Page);

        await Expect(DashboardPage.Stat("total")).ToHaveTextAsync("0");
        await Expect(Page.Locator("body")).Not.ToContainTextAsync(title);
    }

    [Test]
    [Description("TC-EMP-05: the dashboard counts follow a ticket through its lifecycle")]
    public async Task Dashboard_CountsFollowTheTicketLifecycle()
    {
        await RegisterNewEmployeeAsync(Page);

        var title = UniqueTitle("Lifecycle");
        var id = await SubmitTicketAsync(Page, title);
        await SubmitTicketAsync(Page, UniqueTitle("Second"));

        await DashboardPage.OpenEmployeeAsync();
        await Expect(DashboardPage.Stat("total")).ToHaveTextAsync("2");
        await Expect(DashboardPage.Stat("open")).ToHaveTextAsync("2");
        await Expect(DashboardPage.Stat("inprogress")).ToHaveTextAsync("0");
        await Expect(DashboardPage.Stat("resolved")).ToHaveTextAsync("0");

        var tech = await ClaimTicketAsTechAsync(id);
        await DashboardPage.OpenEmployeeAsync();
        await Expect(DashboardPage.Stat("open")).ToHaveTextAsync("1");
        await Expect(DashboardPage.Stat("inprogress")).ToHaveTextAsync("1");

        await ResolveTicketAsTechAsync(tech, "Restarted the service and verified it works.");
        await DashboardPage.OpenEmployeeAsync();
        await Expect(DashboardPage.Stat("inprogress")).ToHaveTextAsync("0");
        await Expect(DashboardPage.Stat("resolved")).ToHaveTextAsync("1");
        await Expect(DashboardPage.AttentionList).ToContainTextAsync(title);

        await TicketDetailsPage.NavigateAsync(id);
        await TicketDetailsPage.ConfirmFixedAsync();
        await Expect(TicketDetailsPage.Status).ToHaveTextAsync("Closed");

        await DashboardPage.OpenEmployeeAsync();
        await Expect(DashboardPage.Stat("resolved")).ToHaveTextAsync("0");
        await Expect(DashboardPage.Stat("total")).ToHaveTextAsync("2");
    }

    [Test]
    [Description("TC-EMP-06: the list shows the assigned technician")]
    public async Task MyTickets_ShowsAssignedTechnician()
    {
        await RegisterNewEmployeeAsync(Page);
        var id = await SubmitTicketAsync(Page, UniqueTitle("Tech"));

        await TicketListPage.OpenMyTicketsAsync();
        await Expect(TicketListPage.Table).ToContainTextAsync("Not yet assigned");

        await ClaimTicketAsTechAsync(id);

        await TicketListPage.OpenMyTicketsAsync();
        await Expect(TicketListPage.Table).ToContainTextAsync(TestConfig.TechnicianName);
    }

    [Test]
    [Description("TC-EMP-07: sorting reorders the list without a page reload")]
    public async Task MyTickets_CanBeSortedByPriority()
    {
        await RegisterNewEmployeeAsync(Page);

        var critical = UniqueTitle("CritOne");
        var low = UniqueTitle("LowOne");
        await SubmitTicketAsync(Page, critical, priority: "Critical");
        await SubmitTicketAsync(Page, low, priority: "Low");

        await TicketListPage.OpenMyTicketsAsync();

        // Default order is newest first, so the Low ticket (submitted last) is on top.
        await Expect(TicketListPage.FirstRow).ToContainTextAsync(low);

        await Page.EvaluateAsync("window.__ajaxMarker = 'still-here'");
        await TicketListPage.SortByAsync("Priority (most urgent first)");

        await Expect(TicketListPage.FirstRow).ToContainTextAsync(critical);
        Assert.That(await Page.EvaluateAsync<string>("window.__ajaxMarker"), Is.EqualTo("still-here"));
    }

    [Test]
    [Description("TC-EMP-08: resolution details appear in their own panel, and the employee has no resolve control")]
    public async Task ResolvedTicket_ShowsResolutionPanel_WithoutResolveControl()
    {
        await RegisterNewEmployeeAsync(Page);
        var id = await SubmitTicketAsync(Page, UniqueTitle("Panel"));

        var tech = await ClaimTicketAsTechAsync(id);
        var notes = $"Replaced the faulty cable {TestData.Token(6)}.";
        await ResolveTicketAsTechAsync(tech, notes);

        await TicketDetailsPage.NavigateAsync(id);
        await Expect(TicketDetailsPage.ResolutionPanel).ToContainTextAsync(notes);
        await Expect(TicketDetailsPage.ResolveButton).ToHaveCountAsync(0);
    }

    [Test]
    [Description("TC-EMP-09: employees cannot reach the staff version of their own ticket")]
    public async Task Employee_CannotOpenStaffTicketPage()
    {
        await RegisterNewEmployeeAsync(Page);
        var id = await SubmitTicketAsync(Page, UniqueTitle("NoStaff"));

        await StaffTicketPage.NavigateAsync(id);

        await Expect(Page).ToHaveURLAsync(new Regex("AccessDenied"));
    }

    [Test]
    [Description("TC-EMP-10: an employee cannot edit a ticket once IT has taken it")]
    public async Task Employee_CannotEditTicketAfterItIsAssigned()
    {
        await RegisterNewEmployeeAsync(Page);
        var id = await SubmitTicketAsync(Page, UniqueTitle("Locked"));
        await ClaimTicketAsTechAsync(id);

        await TicketDetailsPage.NavigateToEditAsync(id);

        await Expect(Page).ToHaveURLAsync(new Regex($"/Tickets/Details/{id}"));
        await Expect(TicketDetailsPage.ErrorMessage).ToContainTextAsync("can no longer be edited");
    }
}