namespace HelpDesk.Tests.E2E.Tests.TestPlan;

[TestFixture]
[Category("F-04")]
public class F04_TechnicianTicketHandlingTests : BaseTest
{
    [Test]
    [Description("TC-13: Claim a new ticket and assign it to the technician.")]
    public async Task TC13_Claim_NewTicket_SetsInProgressAndAssigns()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Claim queue");
        var id = await SubmitTicketAsync(Page, title);

        var tech = await OpenLoggedInPageAsync(TestConfig.TechnicianEmail);
        var staff = new StaffTicketPage(tech);
        await staff.NavigateAsync(id);
        await staff.ClaimAsync();

        await Expect(staff.Status).ToHaveTextAsync("In Progress");
        await Expect(staff.AssignedTo).ToHaveTextAsync(TestConfig.TechnicianName);
    }

    [Test]
    [Description("TC-14: Mark an In Progress ticket as Waiting for User.")]
    public async Task TC14_SetWaitingForUser_ShowsExplanationToRequester()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("Waiting user"));

        var tech = await ClaimTicketAsTechAsync(id);
        var staff = new StaffTicketPage(tech);
        await staff.NavigateAsync(id);
        await staff.MarkWaitingForUserAsync("Please send a screenshot of the error.");

        await Expect(staff.Status).ToHaveTextAsync("Waiting for User");

        var requester = await OpenLoggedInPageAsync(TestConfig.EmployeeEmail);
        var details = new TicketDetailsPage(requester);
        await details.NavigateAsync(id);
        await Expect(details.Timeline).ToContainTextAsync("Please send a screenshot of the error.");
    }

    [Test]
    [Description("TC-15: Resolve an In Progress ticket with valid details.")]
    public async Task TC15_Resolve_WithValidDetails_SetsResolvedAndShowsResolution()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("Resolved details"));

        var tech = await ClaimTicketAsTechAsync(id);
        var staff = new StaffTicketPage(tech);
        await staff.NavigateAsync(id);
        await staff.SubmitResolutionAsync(
            "Checked the device, logs, and configuration.",
            "Faulty network cable.",
            $"Replaced the cable and verified connectivity {TestData.Token()}");

        await Expect(staff.Status).ToHaveTextAsync("Resolved");
        await Expect(staff.ResolutionRecord).ToContainTextAsync("Faulty network cable.");
    }

    [Test]
    [Description("TC-16: Keep internal notes hidden while visible comments remain visible.")]
    public async Task TC16_InternalNote_IsHiddenFromRequester_VisibleCommentIsShown()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("Internal visible"));

        var tech = await ClaimTicketAsTechAsync(id);
        var staff = new StaffTicketPage(tech);
        var internalNote = $"Internal: replaced RAM {TestData.Token()}";
        var visibleComment = $"Visible: we are working on it {TestData.Token()}";

        await staff.NavigateAsync(id);
        await staff.PostUpdateAsync("Troubleshooting note (internal)", internalNote);
        await staff.PostUpdateAsync("Comment to the requester (visible)", visibleComment);

        var requester = await OpenLoggedInPageAsync(TestConfig.EmployeeEmail);
        var details = new TicketDetailsPage(requester);
        await details.NavigateAsync(id);
        await Expect(details.Timeline).ToContainTextAsync(visibleComment);
        await Expect(details.Timeline).Not.ToContainTextAsync(internalNote);
    }
}
