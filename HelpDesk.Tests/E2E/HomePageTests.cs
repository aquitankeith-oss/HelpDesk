using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace HelpDesk.Tests.E2E;

[Parallelizable(ParallelScope.Self)]
[TestFixture]
public class HomePageTests : PageTest
{
    // Replace the port with the one from HelpDesk > Properties > launchSettings.json
    private const string BaseUrl = "https://localhost:7297";

    public override BrowserNewContextOptions ContextOptions()
    {
        return new BrowserNewContextOptions
        {
            IgnoreHTTPSErrors = true
        };
    }

    [Test]
    public async Task HomePage_ShowsWelcomeMessage()
    {
        await Page.GotoAsync(BaseUrl);

        await Expect(Page).ToHaveTitleAsync(new Regex("Home Page"));
        await Expect(Page.Locator("h1")).ToHaveTextAsync("Welcome");
    }
}