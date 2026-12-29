namespace DrUalcman.SampleDatabase.Showcase.Statements;

public static class SqlTextLiteral
{
    public static string Quote(string text)
    {
        string quotedText = "'" + text.Replace("'", "''", StringComparison.Ordinal) + "'";
        return quotedText;
    }
}
