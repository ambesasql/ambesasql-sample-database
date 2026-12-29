using System.Net;
using System.Text.RegularExpressions;

namespace DrUalcman.SampleDatabase.LocalSite.Tests;

internal static partial class SitePages
{
    public const string PUBLIC_ADDRESS = "https://sample.ambesasql.com";

    private static readonly string SiteFolder = RepositoryFolders.Find(AppContext.BaseDirectory).Site;

    public static readonly string[] English = PagesIn(SiteFolder);

    public static readonly string[] Spanish = PagesIn(Path.Combine(SiteFolder, "es"));

    public static IEnumerable<string> All => English.Concat(English.Select(SpanishOf));

    public static string SpanishOf(string englishPath) => "/es" + englishPath;

    public static IEnumerable<string> LinksOf(string html) =>
        LinkPattern().Matches(html).Select(match => WebUtility.HtmlDecode(match.Groups[1].Value));

    public static IEnumerable<string> HeadingLevelsOf(string html) =>
        HeadingPattern().Matches(html).Select(match => match.Groups[1].Value);

    /// <summary>The anchor of each heading under the title, empty when it has none.</summary>
    public static IEnumerable<string> AnchorsOf(string html) =>
        AnchorPattern().Matches(html[..html.IndexOf("</main>", StringComparison.Ordinal)]).Select(match => match.Groups[1].Value);

    private static string[] PagesIn(string folder) => Directory.GetFiles(folder, "*.html")
        .Select(file => Path.GetFileNameWithoutExtension(file))
        .Where(name => name != "404")
        .Select(name => name == "index" ? "/" : "/" + name)
        .Order(StringComparer.Ordinal)
        .ToArray();

    [GeneratedRegex("(?:href|src)=\"([^\"]*)\"")]
    private static partial Regex LinkPattern();

    [GeneratedRegex("<h[23](?: id=\"([^\"]*)\")?[ >]")]
    private static partial Regex AnchorPattern();

    [GeneratedRegex("<h([1-6])[ >]")]
    private static partial Regex HeadingPattern();
}
