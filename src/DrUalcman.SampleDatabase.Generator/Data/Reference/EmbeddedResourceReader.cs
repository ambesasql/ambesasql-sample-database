namespace DrUalcman.SampleDatabase.Generator.Data.Reference;

/// <summary>The lines of a list embedded in the generator (ReferenceData/), without empty lines.</summary>
public static class EmbeddedResourceReader
{
    public static IReadOnlyList<string> ReadLines(string fileName)
    {
        string resourceName = "ReferenceData." + fileName;
        using Stream resourceStream = typeof(EmbeddedResourceReader).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"The generator has no list {resourceName}.");
        using StreamReader reader = new StreamReader(resourceStream);
        List<string> lines = reader.ReadToEnd()
            .Split('\n')
            .Select(line => line.TrimEnd('\r'))
            .Where(line => line.Length > 0)
            .ToList();
        return lines;
    }

    /// <summary>The rows of a list separated by semicolons, without its header.</summary>
    public static IReadOnlyList<string[]> ReadRows(string fileName) =>
        ReadLines(fileName).Skip(1).Select(line => line.Split(';')).ToList();
}
