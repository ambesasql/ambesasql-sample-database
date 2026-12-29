using System.Text.RegularExpressions;

namespace DrUalcman.SampleDatabase.LocalSite;

/// <summary>The anchor of each heading of the content: the one it has, or its English text; the same in both languages.</summary>
public static partial class HeadingAnchors
{
    public static string Write(string page, string englishPage)
    {
        string[] anchors = [.. Headings(englishPage).Select(AnchorOf)];
        if (anchors.Distinct().Count() != anchors.Length)
        {
            throw new InvalidDataException($"Two headings of a page have the same anchor: {string.Join(", ", anchors)}");
        }

        int position = 0;
        return Heading().Replace(page, heading =>
            $"<h{heading.Groups["level"].Value} id=\"{anchors[position++]}\">{heading.Groups["text"].Value}</h{heading.Groups["level"].Value}>");
    }

    private static IEnumerable<Match> Headings(string page) => Heading().Matches(page);

    private static string AnchorOf(Match heading)
    {
        string id = heading.Groups["id"].Value;
        string text = Tag().Replace(heading.Groups["text"].Value, string.Empty).Replace("®", string.Empty).ToLowerInvariant();
        return id.Length > 0 ? id : Separators().Replace(StepNumber().Replace(text, string.Empty), "-").Trim('-');
    }

    [GeneratedRegex("<h(?<level>[23])(?: id=\"(?<id>[^\"]+)\")?>(?<text>.*?)</h\\k<level>>", RegexOptions.Singleline)]
    private static partial Regex Heading();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tag();

    [GeneratedRegex("^\\d+\\. ")]
    private static partial Regex StepNumber();

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex Separators();
}
