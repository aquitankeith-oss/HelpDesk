namespace HelpDesk.Tests.E2E.Tests.Admin;

[TestFixture]
[Category("admin")]
public class AdminPriorityTests : BaseTest
{
    private static string ListUrl => $"{TestConfig.BaseUrl}/AdminPriorities";

    private static async Task OpenEditAsync(IPage admin, string priority)
    {
        await admin.GotoAsync(ListUrl);
        await admin.GetByRole(AriaRole.Row, new() { Name = priority })
            .GetByRole(AriaRole.Link, new() { Name = "Edit" }).ClickAsync();
    }

    private static Task SaveAsync(IPage admin) =>
        admin.GetByRole(AriaRole.Button, new() { Name = "Save changes" }).ClickAsync();

    private static async Task SetTargetAsync(IPage admin, string priority, int hours)
    {
        await OpenEditAsync(admin, priority);
        await admin.GetByLabel("Resolution target (hours)").FillAsync(hours.ToString());
        await SaveAsync(admin);
    }

    private static async Task RenameAsync(IPage admin, string from, string to)
    {
        await OpenEditAsync(admin, from);
        await admin.GetByLabel("Name", new() { Exact = true }).FillAsync(to);
        await SaveAsync(admin);
    }

    [Test]
    [Description("TC-ADM-20: the four priorities are listed and cannot be added or deleted")]
    public async Task Priorities_AreListed_WithoutAddOrDelete()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await admin.GotoAsync(ListUrl);

        var table = admin.Locator("#priority-table");
        foreach (var name in new[] { "Critical", "High", "Medium", "Low" })
        {
            await Expect(table).ToContainTextAsync(name);
        }

        await Expect(admin.GetByRole(AriaRole.Button, new() { Name = "Delete" })).ToHaveCountAsync(0);
        await Expect(admin.GetByRole(AriaRole.Link, new() { Name = "New priority" })).ToHaveCountAsync(0);
    }

    [Test]
    [Description("TC-ADM-21: changing a resolution target keeps existing tickets valid")]
    public async Task ChangingTarget_KeepsExistingTicketsValid()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("PrioHistory"), priority: "Medium");

        try
        {
            await SetTargetAsync(admin, "Medium", 25);
            await Expect(admin.Locator("#status-success")).ToContainTextAsync("was updated");
            await Expect(admin.GetByRole(AriaRole.Row, new() { Name = "Medium" })).ToContainTextAsync("25 hours");

            var response = await new StaffTicketPage(admin).NavigateAsync(id);
            Assert.That(response!.Status, Is.EqualTo(200));
            await Expect(admin.Locator("body")).ToContainTextAsync("Medium");
        }
        finally
        {
            await SetTargetAsync(admin, "Medium", 24);
        }
    }

    [Test]
    [Description("TC-ADM-22: a duplicate priority name is rejected")]
    public async Task DuplicatePriorityName_IsRejected()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await RenameAsync(admin, "Medium", "High");
        await Expect(admin.GetByText("A priority with this name already exists.")).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-ADM-23: targets that break the urgency order are rejected")]
    public async Task TargetOutOfOrder_IsRejected()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await SetTargetAsync(admin, "Critical", 100);   // longer than High, Medium and Low
        await Expect(admin.GetByText("Resolution targets cannot get shorter")).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-ADM-24: an empty priority name shows a validation message")]
    public async Task EmptyPriorityName_ShowsValidation()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await RenameAsync(admin, "Medium", "");
        await Expect(admin.GetByText("Priority name is required.")).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-ADM-25: a priority can be renamed")]
    public async Task Priority_CanBeRenamed()
    {
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        try
        {
            await RenameAsync(admin, "Low", "Lowest");
            await Expect(admin.Locator("#status-success")).ToContainTextAsync("was updated");
            await Expect(admin.Locator("#priority-table")).ToContainTextAsync("Lowest");
        }
        finally
        {
            await RenameAsync(admin, "Lowest", "Low");
        }
    }
}