namespace HelpDesk.Tests.E2E.Tests.TestPlan;

[TestFixture]
[Category("F-04")]
public class F04_TechnicianTicketHandlingTests : BaseTest
{
    [Test]
    [Description("TC-31: Claim a New ticket.")]
    public async Task TC31_Claim_NewTicket_SetsInProgressAndAssigns()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Claim queue");
        var id = await SubmitTicketAsync(Page, title);

        var tech = await OpenLoggedInPageAsync(TestConfig.TechnicianEmail);
        var staff = new StaffTicketPage(tech);
        await staff.OpenQueueAsync(title);
        await Expect(staff.Table).ToContainTextAsync(title);

        await staff.NavigateAsync(id);
        await staff.ClaimAsync();

        await Expect(staff.Status).ToHaveTextAsync("In Progress");
        await Expect(staff.AssignedTo).ToHaveTextAsync(TestConfig.TechnicianName);
        await Expect(staff.AssignmentHistory).ToContainTextAsync(TestConfig.TechnicianName);
        await Expect(staff.AssignmentHistory).ToContainTextAsync("Current");
    }

    [Test]
    [Description("TC-32: Look for a claimed ticket in the queue and for the Claim button.")]
    public async Task TC32_Claim_ClaimedTicket_LeavesQueueAndCannotBeClaimedAgain()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Claim gone");
        var id = await SubmitTicketAsync(Page, title);

        var tech = await ClaimTicketAsTechAsync(id);
        var staff = new StaffTicketPage(tech);

        await staff.NavigateAsync(id);
        await Expect(staff.Status).ToHaveTextAsync("In Progress");
        await Expect(staff.ClaimButton).ToHaveCountAsync(0);

        await staff.OpenQueueAsync(title);
        await Expect(staff.RowForTitle(title)).ToHaveCountAsync(0);
    }

    [Test]
    [Description("TC-33: Find a claimed ticket in My tickets.")]
    public async Task TC33_Claim_ClaimedTicket_AppearsInMyList()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Mine list");
        var id = await SubmitTicketAsync(Page, title);

        var tech = await ClaimTicketAsTechAsync(id);
        var staff = new StaffTicketPage(tech);
        await staff.OpenMineAsync(title);

        await Expect(staff.Table).ToBeVisibleAsync();
        var row = staff.RowForTitle(title);
        await Expect(row).ToContainTextAsync(title);
        await Expect(row).ToContainTextAsync("In Progress");
    }

    [Test]
    [Description("TC-34: Mark an In Progress ticket as Waiting for User with an explanation.")]
    public async Task TC34_SetWaitingForUser_ShowsExplanationToRequester()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Waiting user");
        var id = await SubmitTicketAsync(Page, title);

        var tech = await ClaimTicketAsTechAsync(id);
        var staff = new StaffTicketPage(tech);
        var explanation = $"Please send a screenshot of the error {TestData.Token()}";
        await staff.NavigateAsync(id);
        await staff.MarkWaitingForUserAsync(explanation);
        await Expect(staff.Status).ToHaveTextAsync("Waiting for User");

        var requester = await OpenLoggedInPageAsync(TestConfig.EmployeeEmail);
        var details = new TicketDetailsPage(requester);
        await details.NavigateAsync(id);
        await Expect(details.Status).ToHaveTextAsync("Waiting for User");
        await Expect(details.Timeline).ToContainTextAsync(explanation);
    }

    [Test]
    [Description("TC-35: Resolve an In Progress ticket with valid details.")]
    public async Task TC35_Resolve_WithValidDetails_SetsResolvedAndShowsResolution()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Resolved details");
        var id = await SubmitTicketAsync(Page, title);

        var tech = await ClaimTicketAsTechAsync(id);
        var staff = new StaffTicketPage(tech);
        var steps = "Checked the device, the logs and the configuration.";
        var rootCause = "Faulty network cable.";
        var resolution = $"Replaced the cable and verified connectivity {TestData.Token()}";

        await staff.NavigateAsync(id);
        await staff.SubmitResolutionAsync(steps, rootCause, resolution);

        await Expect(staff.Status).ToHaveTextAsync("Resolved");
        await Expect(staff.ResolutionRecord).ToContainTextAsync(steps);
        await Expect(staff.ResolutionRecord).ToContainTextAsync(rootCause);
        await Expect(staff.ResolutionRecord).ToContainTextAsync(resolution);

        var requester = await OpenLoggedInPageAsync(TestConfig.EmployeeEmail);
        var details = new TicketDetailsPage(requester);
        await details.NavigateAsync(id);
        await Expect(details.Status).ToHaveTextAsync("Resolved");
        await Expect(details.ResolutionPanel).ToContainTextAsync(resolution);
    }

    [Test]
    [Description("TC-36: Resolve with 9-character troubleshooting steps (one below the minimum).")]
    public async Task TC36_Resolve_WithNineCharacterSteps_IsRejected()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Steps short");
        var id = await SubmitTicketAsync(Page, title);

        var tech = await ClaimTicketAsTechAsync(id);
        var staff = new StaffTicketPage(tech);
        await staff.NavigateAsync(id);
        await staff.SubmitResolutionAsync("Too short", null, "Replaced the faulty cable and tested it.");

        await Expect(tech.GetByText("Troubleshooting steps taken must be between 10 and 2000 characters.", new() { Exact = true }))
            .ToBeVisibleAsync();
        await Expect(staff.ErrorMessage).ToHaveCountAsync(0);
        await Expect(staff.Status).ToHaveTextAsync("In Progress");
        await Expect(staff.ResolutionRecord).ToHaveCountAsync(0);
    }

    [Test]
    [Description("TC-37: Resolve with an empty form.")]
    public async Task TC37_Resolve_WithEmptyForm_IsRejected()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Resolve empty");
        var id = await SubmitTicketAsync(Page, title);

        var tech = await ClaimTicketAsTechAsync(id);
        var staff = new StaffTicketPage(tech);
        await staff.NavigateAsync(id);
        await staff.ClickResolveAsync();

        await Expect(tech.GetByText("Please record the troubleshooting steps you took.", new() { Exact = true }))
            .ToBeVisibleAsync();
        await Expect(tech.GetByText("Please describe how the problem was resolved.", new() { Exact = true }))
            .ToBeVisibleAsync();
        await Expect(staff.Status).ToHaveTextAsync("In Progress");
        await Expect(staff.ResolutionRecord).ToHaveCountAsync(0);
    }

    [Test]
    [Description("TC-38: Resolve with exactly 10-character steps and description (the minimum).")]
    public async Task TC38_Resolve_WithTenCharacterFields_IsAccepted()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Ten chars");
        var id = await SubmitTicketAsync(Page, title);

        var tech = await ClaimTicketAsTechAsync(id);
        var staff = new StaffTicketPage(tech);
        await staff.NavigateAsync(id);
        await staff.SubmitResolutionAsync("Restarted.", null, "Fixed now.");

        await Expect(staff.Status).ToHaveTextAsync("Resolved");
        await Expect(staff.ErrorMessage).ToHaveCountAsync(0);
        await Expect(staff.ResolutionRecord).ToContainTextAsync("Restarted.");
        await Expect(staff.ResolutionRecord).ToContainTextAsync("Fixed now.");
    }

    [Test]
    [Description("TC-39: Look for the resolve form on a Waiting for User ticket.")]
    public async Task TC39_Resolve_OnWaitingForUserTicket_IsNotAvailable()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Waiting resolve");
        var id = await SubmitTicketAsync(Page, title);

        var tech = await ClaimTicketAsTechAsync(id);
        var staff = new StaffTicketPage(tech);
        await staff.NavigateAsync(id);
        await staff.MarkWaitingForUserAsync("Please provide more information.");

        await Expect(staff.Status).ToHaveTextAsync("Waiting for User");
        await Expect(staff.ResolveButton).ToHaveCountAsync(0);
        await Expect(staff.ResumeButton).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-40: Post an internal note and a visible comment.")]
    public async Task TC40_InternalNote_IsHiddenFromRequester_VisibleCommentIsShown()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Internal visible");
        var id = await SubmitTicketAsync(Page, title);

        var tech = await ClaimTicketAsTechAsync(id);
        var staff = new StaffTicketPage(tech);
        var internalNote = $"Internal: replaced RAM {TestData.Token()}";
        var visibleComment = $"Visible: we are working on it {TestData.Token()}";

        await staff.NavigateAsync(id);
        await staff.PostUpdateAsync("Troubleshooting note (internal)", internalNote);
        await Expect(staff.Timeline).ToContainTextAsync(internalNote);
        await Expect(staff.Timeline).ToContainTextAsync("Internal, hidden from requester");

        await staff.PostUpdateAsync("Comment to the requester (visible)", visibleComment);
        await Expect(staff.Timeline).ToContainTextAsync(visibleComment);

        var requester = await OpenLoggedInPageAsync(TestConfig.EmployeeEmail);
        var details = new TicketDetailsPage(requester);
        await details.NavigateAsync(id);
        await Expect(details.Timeline).ToContainTextAsync(visibleComment);
        await Expect(details.Timeline).Not.ToContainTextAsync(internalNote);
    }
}
