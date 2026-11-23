using System.Text.RegularExpressions;
using NUnit.Framework;

namespace HelpDesk.Tests.E2E;

[TestFixture]
public class HomePageTests : E2ETestBase
{
    [Test]
    public async Task HomePage_ShowsWelcomeMessage()
    {
        await Page.GotoAsync(BaseUrl);

        await Expect(Page).ToHaveTitleAsync(new Regex("Home Page"));
        await Expect(Page.Locator("h1")).ToHaveTextAsync("Welcome");
    }
}