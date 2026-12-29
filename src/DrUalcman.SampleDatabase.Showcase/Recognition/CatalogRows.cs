using System.Text.Json;

namespace DrUalcman.SampleDatabase.Showcase.Recognition;

public static class CatalogRows
{
    public static string? TextOf(JsonElement row, string columnName)
    {
        string? text = null;
        if (row.TryGetProperty(columnName, out JsonElement value) && value.ValueKind != JsonValueKind.Null)
        {
            text = value.ValueKind == JsonValueKind.String ? value.GetString() : value.GetRawText();
        }
        return text;
    }

    public static long? NumberOf(JsonElement row, string columnName)
    {
        long? number = null;
        if (row.TryGetProperty(columnName, out JsonElement value) && value.ValueKind == JsonValueKind.Number)
        {
            number = value.GetInt64();
        }
        return number;
    }

    public static bool IsYes(JsonElement row, string columnName)
    {
        bool isYes = TextOf(row, columnName) == "YES";
        return isYes;
    }
}
