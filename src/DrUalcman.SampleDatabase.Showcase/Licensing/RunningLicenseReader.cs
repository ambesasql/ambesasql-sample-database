using System.Text.Json;
using AmbesaSql.Entities.Interfaces.SQL;
using AmbesaSql.Entities.Sql;

namespace DrUalcman.SampleDatabase.Showcase.Licensing;

public static class RunningLicenseReader
{
    public const string LICENSE_QUERY =
        "SELECT EDITION, STATUS, EXPIRES_ON, MAX_DATABASES, REQUEST_CODE, WARNING, ENGINE_MODE, FILE_NAME FROM INFORMATION_SCHEMA.LICENSE";

    public static async Task<RunningLicense> ReadAsync(IAmbesaSqlDatabases databases)
    {
        await using IDatabaseSession session = await databases.OpenAsync();
        IReadOnlyList<SqlStatementResult> results = await session.ExecuteAsync(LICENSE_QUERY);
        using JsonDocument rows = JsonDocument.Parse(results[^1].RowsJson ?? "[]");
        JsonElement license = rows.RootElement[0];
        RunningLicense runningLicense = new RunningLicense(
            TextOf(license, "EDITION") ?? "COMMUNITY",
            TextOf(license, "STATUS"),
            TextOf(license, "EXPIRES_ON"),
            NumberOf(license, "MAX_DATABASES"),
            TextOf(license, "REQUEST_CODE"),
            TextOf(license, "WARNING"),
            TextOf(license, "ENGINE_MODE"),
            TextOf(license, "FILE_NAME"));
        return runningLicense;
    }

    private static string? TextOf(JsonElement row, string columnName)
    {
        string? text = null;
        if (row.TryGetProperty(columnName, out JsonElement value) && value.ValueKind != JsonValueKind.Null)
        {
            text = value.ValueKind == JsonValueKind.String ? value.GetString() : value.GetRawText();
        }
        return text;
    }

    private static int? NumberOf(JsonElement row, string columnName)
    {
        int? number = null;
        if (row.TryGetProperty(columnName, out JsonElement value) && value.ValueKind == JsonValueKind.Number)
        {
            number = value.GetInt32();
        }
        return number;
    }
}
