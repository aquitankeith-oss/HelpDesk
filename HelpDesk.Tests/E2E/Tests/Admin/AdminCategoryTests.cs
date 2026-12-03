namespace HelpDesk.Tests.E2E.Tests.Admin;

[TestFixture]
[Category("admin")]
public class AdminCategoryTests : BaseTest
{
    private static async Task CreateCategoryAsync(IPage admin, string name)
    {
        await admin.GotoAsync($"{TestConfig.BaseUrl}/AdminCategories/Create");
        await admin.GetByLabel("Name", new() { Exact = true }).FillAsync(name);
        await admin.GetByRole(AriaRole.Button, new() { Name = "Create category" }).ClickAsync();
    }

    private static async Task SetActiveAsync(IPage admin, string name, bool active)
    {
        await admin.GotoAsync($"{TestConfig.BaseUrl}/AdminCategories");
        await admin.GetByRole(AriaRole.Row, new() { Name = name })
            .GetByRole(AriaRole.Link, new() { Name = "Edit" }).ClickAsync();

        var box = admin.GetByLabel("Active", new() { Exact = true });
        if (active) await box.CheckAsync(); else await box.UncheckAsync();

        await admin.GetByRole(AriaRole.Button, new() { Name = "Save changes" }).ClickAsync();
    }

    [Test]
    [Description("TC-ADM-30: a duplicate category name is rejected")]
    public async Task DuplicateCategoryName_IsRejected()
    {
        var name = UniqueTitle("Dup");
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);

        await CreateCategoryAsync(admin, name);
        await Expect(admin.Locator("#category-table")).ToContainTextAsync(name);

        await CreateCategoryAsync(admin, name);
        await Expect(admin.GetByText("A category with this name already exists.")).ToBeVisibleAsync();
    }

    [Test]
    [Description("TC-ADM-31: deactivating a category keeps its tickets and hides it from new tickets")]
    public async Task DeactivatedCategory_KeepsHistory_AndIsHiddenFromNewTickets()
    {
        var name = UniqueTitle("Retire");
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await CreateCategoryAsync(admin, name);

        await LoginAndWaitAsync(TestConfig.EmployeeEmail);
        var id = await SubmitTicketAsync(Page, UniqueTitle("InRetired"), category: name);

        await SetActiveAsync(admin, name, active: false);
        await Expect(admin.Locator("#status-success")).ToContainTextAsync("was updated");

        var row = admin.GetByRole(AriaRole.Row, new() { Name = name });
        await Expect(row).ToContainTextAsync("Inactive");
        await Expect(row.Locator("td").Nth(2)).ToHaveTextAsync("1");   // the ticket count is kept

        // The old ticket is still there and still shows the category.
        var response = await new StaffTicketPage(admin).NavigateAsync(id);
        Assert.That(response!.Status, Is.EqualTo(200));
        await Expect(admin.Locator("body")).ToContainTextAsync(name);

        // New tickets can no longer pick it.
        await Page.GotoAsync($"{TestConfig.BaseUrl}/Tickets/Create");
        await Expect(Page.GetByLabel("Category", new() { Exact = true })).Not.ToContainTextAsync(name);
    }

    [Test]
    [Description("TC-ADM-32: a deactivated category can be activated again")]
    public async Task DeactivatedCategory_CanBeReactivated()
    {
        var name = UniqueTitle("Revive");
        var admin = await OpenLoggedInPageAsync(TestConfig.AdminEmail);
        await CreateCategoryAsync(admin, name);

        await SetActiveAsync(admin, name, active: false);
        await Expect(admin.GetByRole(AriaRole.Row, new() { Name = name })).ToContainTextAsync("Inactive");

        await SetActiveAsync(admin, name, active: true);
        await Expect(admin.GetByRole(AriaRole.Row, new() { Name = name })).Not.ToContainTextAsync("Inactive");
    }
}