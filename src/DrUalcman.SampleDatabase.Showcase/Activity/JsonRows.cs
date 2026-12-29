using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace DrUalcman.SampleDatabase.Showcase.Activity;

public static class JsonRows
{
    private static readonly JsonSerializerOptions IndentedOptions = new JsonSerializerOptions
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static IReadOnlyList<JsonElement> Of(string? rowsJson)
    {
        IReadOnlyList<JsonElement> rows = [];
        if (!string.IsNullOrWhiteSpace(rowsJson))
        {
            using JsonDocument document = JsonDocument.Parse(rowsJson);
            if (document.RootElement.ValueKind == JsonValueKind.Array)
            {
                rows = document.RootElement.EnumerateArray().Select(row => row.Clone()).ToList();
            }
        }
        return rows;
    }

    public static JsonElement? PropertyOf(JsonElement element, string propertyName)
    {
        JsonElement? propertyValue = null;
        if (element.ValueKind == JsonValueKind.Object)
        {
            propertyValue = element.EnumerateObject()
                .Where(property => string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
                .Select(property => (JsonElement?)property.Value)
                .FirstOrDefault();
        }
        return propertyValue;
    }

    public static string? TextOf(JsonElement element, string propertyName)
    {
        JsonElement? propertyValue = PropertyOf(element, propertyName);
        string? text = null;
        if (propertyValue is JsonElement value && value.ValueKind != JsonValueKind.Null)
        {
            text = value.ValueKind == JsonValueKind.String ? value.GetString() : value.GetRawText();
        }
        return text;
    }

    public static long? IntegerOf(JsonElement element, string propertyName)
    {
        JsonElement? propertyValue = PropertyOf(element, propertyName);
        long? integer = null;
        if (propertyValue is JsonElement value && value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out long readInteger))
        {
            integer = readInteger;
        }
        else if (propertyValue is JsonElement textValue && textValue.ValueKind == JsonValueKind.String
            && long.TryParse(textValue.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out long parsedInteger))
        {
            integer = parsedInteger;
        }
        return integer;
    }

    public static decimal? DecimalOf(JsonElement element, string propertyName)
    {
        JsonElement? propertyValue = PropertyOf(element, propertyName);
        decimal? number = null;
        if (propertyValue is JsonElement value && value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out decimal readNumber))
        {
            number = readNumber;
        }
        else if (propertyValue is JsonElement textValue && textValue.ValueKind == JsonValueKind.String
            && decimal.TryParse(textValue.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal parsedNumber))
        {
            number = parsedNumber;
        }
        return number;
    }

    public static bool IsTrue(JsonElement element, string propertyName)
    {
        JsonElement? propertyValue = PropertyOf(element, propertyName);
        bool isTrue = propertyValue is JsonElement value && value.ValueKind == JsonValueKind.True;
        return isTrue;
    }

    public static string Indented(string? rowsJson)
    {
        string indentedJson = string.Empty;
        if (!string.IsNullOrWhiteSpace(rowsJson))
        {
            using JsonDocument document = JsonDocument.Parse(rowsJson);
            indentedJson = JsonSerializer.Serialize(document.RootElement, IndentedOptions);
        }
        return indentedJson;
    }
}
