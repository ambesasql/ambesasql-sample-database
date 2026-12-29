using System.Globalization;

namespace DrUalcman.SampleDatabase.Showcase.Encryption;

public sealed record EncryptedTable(string Name, long? Rows, string? Comment)
{
    public string RowsText => Rows?.ToString("N0", CultureInfo.InvariantCulture) ?? "— (NULL without the password)";

    public string CommentText => Comment ?? string.Empty;
}
