using System.Net;
using System.Text.RegularExpressions;

namespace DrUalcman.SampleDatabase.LocalSite.Tests;

public sealed partial class PageShellTests(RunningSite site) : IClassFixture<RunningSite>
{
    private const string START = "<footer";
    private const string END = "</footer>";

    [Fact]
    public void Every_page_has_the_header_and_the_footer_of_its_home_page()
    {
        PageShell shell = new(site.Folders.Site);

        Assert.NotEmpty(shell.PageFiles);
        Assert.All(shell.PageFiles, file => Assert.True(shell.Compose(file) == PageShell.Read(file),
            $"{file} is different: run the project DrUalcman.SampleDatabase.LocalSite with the argument shell."));
    }

    [Fact]
    public async Task The_page_of_the_404_has_the_same_footer()
    {
        Assert.Equal(await FooterOfAsync("/"), await FooterOfAsync("/404.html"));
    }

    [Fact]
    public async Task Both_languages_link_to_the_same_places_in_the_same_order()
    {
        string english = await FooterOfAsync("/");
        string spanish = await FooterOfAsync("/es/");

        Assert.Equal(SitePages.LinksOf(english), SitePages.LinksOf(spanish).Select(EnglishOf));
    }

    [Theory]
    [InlineData("/", "footer-en.txt")]
    [InlineData("/es/", "footer-es.txt")]
    public async Task The_footer_has_every_group_and_every_link(string home, string expectedFile)
    {
        List<string> found = [];
        foreach (Match match in TitleOrLink().Matches(await FooterOfAsync(home)))
        {
            string text = WebUtility.HtmlDecode(match.Groups["text"].Value);
            string address = match.Groups["address"].Value;
            found.Add(address.Length == 0 ? text : $"{text} > {await DestinationOfAsync(address)}");
        }

        Assert.Equal(await File.ReadAllLinesAsync(Path.Combine(AppContext.BaseDirectory, expectedFile)), found);
    }

    [Theory]
    [InlineData("/", "https://ambesasql.com/docs/search")]
    [InlineData("/es/", "https://ambesasql.com/es/docs/buscar")]
    public async Task The_footer_has_the_search_box_of_its_language_and_it_can_be_sent(string home, string search)
    {
        HttpResponseMessage response = await site.Client.GetAsync(home);

        Assert.Contains($"<form class=\"site-search\" action=\"{search}\" method=\"get\" role=\"search\">", await FooterOfAsync(home));
        Assert.Contains("form-action https://ambesasql.com;", response.Headers.GetValues("Content-Security-Policy").Single());
    }

    private static string EnglishOf(string link) => link.StartsWith("/es/", StringComparison.Ordinal) ? link[3..] : link;

    [GeneratedRegex("<(?:h2 class=\"site-footer-title\"|a href=\"(?<address>[^\"]*)\")>(?<text>[^<]*)</")]
    private static partial Regex TitleOrLink();

    private async Task<string> DestinationOfAsync(string address)
    {
        HttpResponseMessage response = await site.Client.GetAsync(address);
        return response.Headers.Location?.OriginalString ?? SitePages.PUBLIC_ADDRESS + address;
    }

    private async Task<string> FooterOfAsync(string path)
    {
        string html = await site.Client.GetStringAsync(path);
        return html[html.IndexOf(START, StringComparison.Ordinal)..html.IndexOf(END, StringComparison.Ordinal)].ReplaceLineEndings("\n");
    }
}
