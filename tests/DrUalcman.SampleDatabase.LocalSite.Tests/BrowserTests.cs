using Microsoft.Playwright;

namespace DrUalcman.SampleDatabase.LocalSite.Tests;

[Trait("Category", "Browser")]
public sealed class BrowserTests(RunningSite site) : IClassFixture<RunningSite>
{
    [Theory]
    [InlineData(1280)]
    [InlineData(390)]
    public async Task Every_page_fits_the_window_and_loads_without_errors(int width)
    {
        using IPlaywright playwright = await Playwright.CreateAsync();
        await using IBrowser edge = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Channel = "msedge", Headless = true });
        IPage page = await edge.NewPageAsync(new BrowserNewPageOptions { Locale = "en-US" });
        await page.SetViewportSizeAsync(width, 900);
        List<string> problems = [];
        page.Console += (_, message) =>
        {
            if (message.Type == "error")
            {
                problems.Add(message.Text);
            }
        };

        foreach (string path in SitePages.All)
        {
            await page.GotoAsync(site.Address + path);
            int contentWidth = await page.EvaluateAsync<int>("document.documentElement.scrollWidth");
            if (contentWidth > width)
            {
                problems.Add($"{path} is {contentWidth} pixels wide");
            }
        }

        Assert.Empty(problems);
    }

    [Theory]
    [InlineData("/", "/triggers")]
    [InlineData("/es/", "/es/triggers")]
    public async Task A_click_anywhere_on_a_card_goes_to_its_page(string path, string target)
    {
        using IPlaywright playwright = await Playwright.CreateAsync();
        await using IBrowser edge = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Channel = "msedge", Headless = true });
        IPage page = await edge.NewPageAsync(new BrowserNewPageOptions { Locale = "en-US" });
        await page.GotoAsync(site.Address + path);
        ILocator card = page.Locator($".card:has(h3 a[href='{target}'])");
        LocatorBoundingBoxResult box = (await card.BoundingBoxAsync())!;

        await card.ClickAsync(new LocatorClickOptions { Position = new Position { X = box.Width - 5, Y = box.Height - 5 } });
        await page.WaitForURLAsync(site.Address + target);

        Assert.Equal(site.Address + target, page.Url);
    }
}
