namespace DrUalcman.SampleDatabase.LocalSite.Tests;

public sealed class LanguagePairTests(RunningSite site) : IClassFixture<RunningSite>
{
    public static TheoryData<string> EnglishPages() => new(SitePages.English);

    [Fact]
    public void Every_page_is_in_both_languages()
    {
        Assert.Equal(SitePages.English, SitePages.Spanish);
    }

    [Theory]
    [MemberData(nameof(EnglishPages))]
    public async Task Both_languages_have_the_same_structure(string englishPath)
    {
        string english = await site.Client.GetStringAsync(englishPath);
        string spanish = await site.Client.GetStringAsync(SitePages.SpanishOf(englishPath));

        Assert.Contains("<html lang=\"en\"", english);
        Assert.Contains("<html lang=\"es\"", spanish);
        Assert.Equal(SitePages.HeadingLevelsOf(english), SitePages.HeadingLevelsOf(spanish));
    }

    [Theory]
    [MemberData(nameof(EnglishPages))]
    public async Task Every_heading_of_the_content_has_the_same_anchor_in_both_languages(string englishPath)
    {
        string english = await site.Client.GetStringAsync(englishPath);
        string spanish = await site.Client.GetStringAsync(SitePages.SpanishOf(englishPath));
        string[] anchors = [.. SitePages.AnchorsOf(english)];

        Assert.True(anchors.All(anchor => anchor.Length > 0), "Run the project DrUalcman.SampleDatabase.LocalSite with the argument shell.");
        Assert.Equal(anchors, SitePages.AnchorsOf(spanish));
        Assert.Equal(anchors.Length, anchors.Distinct().Count());
    }

    [Theory]
    [MemberData(nameof(EnglishPages))]
    public async Task Each_page_names_itself_and_its_translation(string englishPath)
    {
        string spanishPath = SitePages.SpanishOf(englishPath);

        foreach (string path in new[] { englishPath, spanishPath })
        {
            string html = await site.Client.GetStringAsync(path);
            string otherLanguagePath = path == englishPath ? spanishPath : englishPath;

            Assert.Contains($"<link rel=\"canonical\" href=\"{SitePages.PUBLIC_ADDRESS}{path}\">", html);
            Assert.Contains($"hreflang=\"en\" href=\"{SitePages.PUBLIC_ADDRESS}{englishPath}\">", html);
            Assert.Contains($"hreflang=\"es\" href=\"{SitePages.PUBLIC_ADDRESS}{spanishPath}\">", html);
            Assert.Contains($"<a class=\"language\" href=\"{otherLanguagePath}\"", html);
        }
    }

    [Fact]
    public async Task The_sitemap_lists_every_page()
    {
        string sitemap = await site.Client.GetStringAsync("/sitemap.xml");

        Assert.All(SitePages.All, path => Assert.Contains($"<loc>{SitePages.PUBLIC_ADDRESS}{path}</loc>", sitemap));
        Assert.All(MarkdownPages.MarkdownFile.Paths, path => Assert.Contains($"<loc>{SitePages.PUBLIC_ADDRESS}{path}</loc>", sitemap));
        Assert.Equal(SitePages.All.Count() + MarkdownPages.MarkdownFile.Paths.Count, sitemap.Split("<loc>").Length - 1);
    }
}
