namespace DrUalcman.SampleDatabase.LocalSite;

public sealed class PageShell(string siteFolder)
{
    private const string PUBLIC_ADDRESS = "https://sample.ambesasql.com";
    private const string TITLE_END = "</title>";
    private const string CONTENT_START = "<main>";
    private const string CONTENT_END = "</main>";
    private const string CURRENT_PAGE = " aria-current=\"page\"";

    public IEnumerable<string> PageFiles =>
        Directory.GetFiles(siteFolder, "*.html")
            .Concat(Directory.GetFiles(Path.Combine(siteFolder, "es"), "*.html"))
            .Where(file => Path.GetFileName(file) is not ("index.html" or "404.html"));

    public string Compose(string pageFile)
    {
        string home = Read(Path.Combine(Path.GetDirectoryName(pageFile)!, "index.html"));
        string page = Read(pageFile);
        string beforeContent = home[EndOf(home, TITLE_END)..StartOf(home, CONTENT_START)];
        string content = page[StartOf(page, CONTENT_START)..EndOf(page, CONTENT_END)];

        return page[..EndOf(page, TITLE_END)]
            + ForPage(beforeContent, Path.GetFileNameWithoutExtension(pageFile))
            + content
            + home[EndOf(home, CONTENT_END)..];
    }

    public void WriteAll()
    {
        foreach (string pageFile in Directory.GetFiles(Path.Combine(siteFolder, "es"), "*.html"))
        {
            string englishFile = Path.Combine(siteFolder, Path.GetFileName(pageFile));
            string englishPage = Read(englishFile);
            File.WriteAllText(pageFile, HeadingAnchors.Write(Read(pageFile), englishPage));
            File.WriteAllText(englishFile, HeadingAnchors.Write(englishPage, englishPage));
        }

        foreach (string pageFile in PageFiles)
        {
            File.WriteAllText(pageFile, Compose(pageFile));
        }
    }

    public static string Read(string file) => File.ReadAllText(file).ReplaceLineEndings("\n");

    private static string ForPage(string beforeContent, string pageName) => beforeContent
        .Replace($"href=\"{PUBLIC_ADDRESS}/\"", $"href=\"{PUBLIC_ADDRESS}/{pageName}\"")
        .Replace($"href=\"{PUBLIC_ADDRESS}/es/\"", $"href=\"{PUBLIC_ADDRESS}/es/{pageName}\"")
        .Replace("class=\"language\" href=\"/\"", $"class=\"language\" href=\"/{pageName}\"")
        .Replace("class=\"language\" href=\"/es/\"", $"class=\"language\" href=\"/es/{pageName}\"")
        .Replace(CURRENT_PAGE, "")
        .Replace($"<a href=\"/{pageName}\">", $"<a href=\"/{pageName}\"{CURRENT_PAGE}>")
        .Replace($"<a href=\"/es/{pageName}\">", $"<a href=\"/es/{pageName}\"{CURRENT_PAGE}>");

    private static int EndOf(string html, string mark) => StartOf(html, mark) + mark.Length;

    private static int StartOf(string html, string mark)
    {
        int position = html.IndexOf(mark, StringComparison.Ordinal);
        if (position < 0)
        {
            throw new InvalidDataException($"The page has no {mark}: {html[..Math.Min(html.Length, 200)]}");
        }

        return position;
    }
}
