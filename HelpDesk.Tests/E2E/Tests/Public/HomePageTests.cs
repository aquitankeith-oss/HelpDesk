namespace HelpDesk.Tests.E2E.Tests.Public;

[TestFixture]
[Category("public")]
public class HomePageTests : BaseTest
{
	[Test]
	[Description("The home page shows the welcome message")]
	public async Task HomePage_ShowsWelcomeMessage()
	{
		await Page.GotoAsync(TestConfig.BaseUrl);

		await Expect(Page).ToHaveTitleAsync(new Regex("Home Page"));
		await Expect(Page.Locator("h1")).ToHaveTextAsync("Welcome");
	}
}