namespace HelpDesk.Tests.E2E.Tests.TestPlan;

[TestFixture]
[Category("F-03")]
public class F03_RequesterTicketManagementTests : BaseTest
{
    [Test]
    [Description("TC-11: Edit a new ticket and save the changes.")]
    public async Task TC11_Edit_NewTicket_SavesChanges()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var originalTitle = UniqueTitle("Editable ticket");
        var id = await TicketCreatePage.SubmitAsync(originalTitle, "Hardware", "Medium", "Original ticket description.");

        await TicketDetailsPage.NavigateAsync(id);
        await TicketDetailsPage.OpenEditAsync(id);
        var newTitle = UniqueTitle("Updated title");
        await TicketDetailsPage.SaveEditAsync(newTitle, "Updated description for the ticket.");

        await Expect(TicketDetailsPage.Title).ToHaveTextAsync(newTitle);
        await Expect(TicketDetailsPage.Description).ToHaveTextAsync("Updated description for the ticket.");
    }

    [Test]
    [Description("TC-12: Cancel a new ticket.")]
    public async Task TC12_Cancel_NewTicket_SetsStatusCancelled()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await TicketCreatePage.SubmitAsync(UniqueTitle("Cancel ticket"), "Hardware", "Medium", "This ticket will be cancelled.");

        await TicketDetailsPage.NavigateAsync(id);
        await TicketDetailsPage.CancelTicketAsync();

        await Expect(TicketDetailsPage.Status).ToHaveTextAsync("Cancelled");
        await Expect(TicketDetailsPage.EditLink).ToHaveCountAsync(0);
        await Expect(TicketDetailsPage.CancelButton).ToHaveCountAsync(0);
    }

    [Test]
    [Description("TC-13: Add a comment to an open ticket.")]
    public async Task TC13_Comment_OnOpenTicket_AppearsInTimeline()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await TicketCreatePage.SubmitAsync(UniqueTitle("Comment ticket"), "Hardware", "Medium", "This ticket will receive a comment.");
        var comment = $"Additional info {TestData.Token()}";

        await TicketDetailsPage.NavigateAsync(id);
        await TicketDetailsPage.CommentInput.FillAsync(comment);
        await TicketDetailsPage.PostCommentButton.ClickAsync();

        await Expect(TicketDetailsPage.Timeline).ToContainTextAsync(comment);
    }

    [Test]
    [Description("TC-14: Reply to a waiting-ticket request and return it to In Progress.")]
    public async Task TC14_Reply_OnWaitingForUserTicket_ReturnsToInProgress()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await TicketCreatePage.SubmitAsync(UniqueTitle("Waiting reply"), "Hardware", "Medium", "A technician will ask for a screenshot.");

        var tech = await ClaimTicketAsTechAsync(id);
        var staff = new StaffTicketPage(tech);
        await staff.NavigateAsync(id);
        await staff.MarkWaitingForUserAsync("Please send a screenshot.");

        await TicketDetailsPage.NavigateAsync(id);
        await Expect(TicketDetailsPage.Status).ToHaveTextAsync("Awaiting User Response");
        var reply = $"Here is the screenshot {TestData.Token()}";
        await TicketDetailsPage.CommentInput.FillAsync(reply);
        await TicketDetailsPage.PostCommentButton.ClickAsync();

        await Expect(TicketDetailsPage.Status).ToHaveTextAsync("In Progress");
        await Expect(TicketDetailsPage.Timeline).ToContainTextAsync(reply);
    }

    [Test]
    [Description("TC-15: Block editing after a technician claims the ticket.")]
    public async Task TC15_Edit_AfterTechnicianClaimed_IsBlocked()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await TicketCreatePage.SubmitAsync(UniqueTitle("Edit claimed"), "Hardware", "Medium", "This ticket is claimed while testing edit access.");

        await ClaimTicketAsTechAsync(id);
        await TicketDetailsPage.NavigateToEditAsync(id);

        await Expect(Page).ToHaveURLAsync(new Regex($@"/Tickets/Details/{id}"));
        await Expect(TicketDetailsPage.ErrorMessage).ToContainTextAsync("This ticket can no longer be edited because IT has started working on it.");
    }
}
