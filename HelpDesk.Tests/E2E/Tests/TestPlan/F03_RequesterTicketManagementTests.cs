namespace HelpDesk.Tests.E2E.Tests.TestPlan;

[TestFixture]
[Category("F-03")]
public class F03_RequesterTicketManagementTests : BaseTest
{
    [Test]
    [Description("TC-21: Edit the title and description of a New ticket.")]
    public async Task TC21_Edit_NewTicket_SavesChanges()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var originalTitle = UniqueTitle("Editable ticket");
        var id = await TicketCreatePage.SubmitAsync(originalTitle, "Hardware", "Medium",
            "Original ticket description.");

        await TicketDetailsPage.NavigateAsync(id);
        await TicketDetailsPage.OpenEditAsync(id);
        await Expect(TicketDetailsPage.EditTitleInput).ToHaveValueAsync(originalTitle);

        var newTitle = UniqueTitle("Updated title");
        const string newDescription = "Updated description for the ticket.";
        await TicketDetailsPage.SaveEditAsync(newTitle, newDescription);

        await Expect(Page).ToHaveURLAsync(new Regex($@"/Tickets/Details/{id}"));
        await Expect(TicketDetailsPage.SuccessMessage).ToContainTextAsync("Your ticket was updated.");
        await Expect(TicketDetailsPage.Title).ToHaveTextAsync(newTitle);
        await Expect(TicketDetailsPage.Description).ToHaveTextAsync(newDescription);
        await Expect(TicketDetailsPage.Status).ToHaveTextAsync("New");
    }

    [Test]
    [Description("TC-22: Edit a ticket with a 4-character title.")]
    public async Task TC22_Edit_WithFourCharacterTitle_IsRejected()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var originalTitle = UniqueTitle("Original title");
        var id = await TicketCreatePage.SubmitAsync(originalTitle, "Hardware", "Medium",
            "Original description for validation.");

        await TicketDetailsPage.NavigateAsync(id);
        await TicketDetailsPage.OpenEditAsync(id);
        await TicketDetailsPage.EditTitleInput.FillAsync("Help");
        await TicketDetailsPage.SaveChangesButton.ClickAsync();

        await Expect(Page.GetByText("Title must be between 5 and 150 characters.", new() { Exact = true })).ToBeVisibleAsync();

        await TicketDetailsPage.NavigateAsync(id);
        await Expect(TicketDetailsPage.Title).ToHaveTextAsync(originalTitle);
    }

    [Test]
    [Description("TC-23: Change the priority of a New ticket.")]
    public async Task TC23_Edit_PriorityChange_IsRecordedInTimeline()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Priority change");
        var id = await TicketCreatePage.SubmitAsync(title, "Hardware", "Medium",
            "Original description for priority change.");

        await TicketDetailsPage.NavigateAsync(id);
        await TicketDetailsPage.OpenEditAsync(id);
        await TicketDetailsPage.ChangePriorityAsync("High");

        await Expect(Page).ToHaveURLAsync(new Regex($@"/Tickets/Details/{id}"));
        await Expect(TicketDetailsPage.SuccessMessage).ToContainTextAsync("Your ticket was updated.");
        await Expect(TicketDetailsPage.Priority).ToContainTextAsync("High");
        await Expect(TicketDetailsPage.Timeline).ToContainTextAsync("Priority changed from Medium to High.");
    }

    [Test]
    [Description("TC-24: Open the edit page after a technician has claimed the ticket.")]
    public async Task TC24_Edit_AfterTechnicianClaims_IsBlocked()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Claimed edit");
        var id = await TicketCreatePage.SubmitAsync(title, "Hardware", "Medium",
            "This ticket will be claimed by IT.");
        await ClaimTicketAsTechAsync(id);

        await TicketDetailsPage.NavigateToEditAsync(id);

        await Expect(Page).ToHaveURLAsync(new Regex($@"/Tickets/Details/{id}"));
        await Expect(TicketDetailsPage.ErrorMessage).ToContainTextAsync(
            "This ticket can no longer be edited because IT has started working on it.");
    }

    [Test]
    [Description("TC-25: Cancel a New ticket.")]
    public async Task TC25_Cancel_NewTicket_SetsStatusCancelled()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Cancel ticket");
        var id = await TicketCreatePage.SubmitAsync(title, "Hardware", "Medium",
            "This ticket will be cancelled.");

        await TicketDetailsPage.NavigateAsync(id);
        await TicketDetailsPage.CancelTicketAsync();

        await Expect(Page).ToHaveURLAsync(new Regex($@"/Tickets/Details/{id}"));
        await Expect(TicketDetailsPage.SuccessMessage).ToContainTextAsync("Your ticket was cancelled.");
        await Expect(TicketDetailsPage.Status).ToHaveTextAsync("Cancelled");
        await Expect(TicketDetailsPage.Timeline).ToContainTextAsync("Ticket cancelled by the requester.");
        await Expect(TicketDetailsPage.EditLink).ToHaveCountAsync(0);
        await Expect(TicketDetailsPage.CancelButton).ToHaveCountAsync(0);
    }

    [Test]
    [Description("TC-26: Look for the Cancel button after a technician has claimed the ticket.")]
    public async Task TC26_Cancel_AfterTechnicianClaims_IsNotAvailable()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Claimed cancel");
        var id = await TicketCreatePage.SubmitAsync(title, "Hardware", "Medium",
            "This ticket cannot be cancelled after claim.");
        await ClaimTicketAsTechAsync(id);

        await TicketDetailsPage.NavigateAsync(id);

        await Expect(TicketDetailsPage.Status).ToHaveTextAsync("In Progress");
        await Expect(TicketDetailsPage.CancelButton).ToHaveCountAsync(0);
        await Expect(TicketDetailsPage.EditLink).ToHaveCountAsync(0);
    }

    [Test]
    [Description("TC-27: Add a comment to an open ticket.")]
    public async Task TC27_Comment_OnOpenTicket_AppearsInTimeline()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Comment ticket");
        var id = await TicketCreatePage.SubmitAsync(title, "Hardware", "Medium",
            "This ticket will receive a comment.");
        var comment = $"Additional info {TestData.Token()}: the problem happens only in the morning.";

        await TicketDetailsPage.NavigateAsync(id);
        await TicketDetailsPage.CommentInput.FillAsync(comment);
        await TicketDetailsPage.PostCommentButton.ClickAsync();

        await Expect(TicketDetailsPage.SuccessMessage).ToContainTextAsync("Your comment was added.");
        await Expect(TicketDetailsPage.Timeline).ToContainTextAsync(comment);
    }

    [Test]
    [Description("TC-28: Post an empty comment.")]
    public async Task TC28_Comment_Empty_IsRejected()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Empty comment");
        var id = await TicketCreatePage.SubmitAsync(title, "Hardware", "Medium",
            "This ticket will test empty comments.");

        await TicketDetailsPage.NavigateAsync(id);
        var countBefore = await TicketDetailsPage.TimelineEntryCountAsync();

        await TicketDetailsPage.CommentInput.FillAsync("");
        await TicketDetailsPage.PostCommentButton.ClickAsync();

        await TicketDetailsPage.AssertEmptyCommentRejectedAsync();
        await Expect(TicketDetailsPage.Timeline).ToBeVisibleAsync();
        await Expect(TicketDetailsPage.ErrorMessage).ToBeHiddenAsync();
        Assert.That(await TicketDetailsPage.TimelineEntryCountAsync(), Is.EqualTo(countBefore));
    }

    [Test]
    [Description("TC-29: Reply to a technician's question on a Waiting for User ticket.")]
    public async Task TC29_Reply_OnWaitingForUserTicket_ReturnsToInProgress()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Waiting reply");
        var id = await TicketCreatePage.SubmitAsync(title, "Hardware", "Medium",
            "A technician will ask for a screenshot.");

        var tech = await ClaimTicketAsTechAsync(id);
        var staff = new StaffTicketPage(tech);
        await staff.NavigateAsync(id);
        await staff.MarkWaitingForUserAsync("Please send a screenshot.");

        await TicketDetailsPage.NavigateAsync(id);
        await Expect(TicketDetailsPage.Status).ToHaveTextAsync("Waiting for User");

        var reply = $"Here is the screenshot you asked for {TestData.Token()}.";
        await TicketDetailsPage.CommentInput.FillAsync(reply);
        await TicketDetailsPage.PostCommentButton.ClickAsync();

        await Expect(TicketDetailsPage.SuccessMessage).ToContainTextAsync("Your comment was added.");
        await Expect(TicketDetailsPage.Status).ToHaveTextAsync("In Progress");
        await Expect(TicketDetailsPage.Timeline).ToContainTextAsync(reply);
        await Expect(TicketDetailsPage.Timeline).ToContainTextAsync("Status: Waiting for User → In Progress");
    }

    [Test]
    [Description("TC-30: Another employee tries to open the edit page of someone else's ticket.")]
    public async Task TC30_Edit_OtherEmployeesTicket_IsNotFound()
    {
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var title = UniqueTitle("Other employee edit");
        var description = "This description must remain unchanged.";
        var id = await TicketCreatePage.SubmitAsync(title, "Hardware", "Medium", description);

        var employeeTwo = await OpenLoggedInPageAsync(TestConfig.Employee2Email);
        var response = await new TicketDetailsPage(employeeTwo).NavigateToEditAsync(id);

        Assert.That(response, Is.Not.Null);
        Assert.That(response!.Status, Is.EqualTo(404));
        await Expect(employeeTwo.GetByRole(AriaRole.Heading, new() { Name = "Edit ticket" })).ToHaveCountAsync(0);

        await TicketDetailsPage.NavigateAsync(id);
        await Expect(TicketDetailsPage.Title).ToHaveTextAsync(title);
        await Expect(TicketDetailsPage.Description).ToHaveTextAsync(description);
    }
}
