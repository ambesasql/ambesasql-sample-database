using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace DrUalcman.SampleDatabase.Generator.Data;

/// <summary>How each value of the data is written in an INSERT of AmbesaSQL®.</summary>
public static class SqlLiteral
{
    public const string NULL = "NULL";

    private static readonly JsonSerializerOptions JsonTextOptions = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string Text(string value) => "'" + value.Replace("'", "''") + "'";

    public static string OptionalText(string? value) => value is null ? NULL : Text(value);

    public static string Number(decimal value) => value.ToString(CultureInfo.InvariantCulture);

    public static string OptionalNumber(decimal? value) => value is null ? NULL : Number(value.Value);

    public static string Integer(long value) => value.ToString(CultureInfo.InvariantCulture);

    public static string OptionalInteger(long? value) => value is null ? NULL : Integer(value.Value);

    public static string Boolean(bool value) => value ? "TRUE" : "FALSE";

    public static string Date(DateOnly value) => "'" + value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "'";

    public static string Time(TimeOnly value) => "'" + value.ToString("HH:mm", CultureInfo.InvariantCulture) + "'";

    public static string Timestamp(DateTimeOffset value) => "'" + value.ToString("yyyy-MM-dd HH:mm:sszzz", CultureInfo.InvariantCulture) + "'";

    public static string OptionalTimestamp(DateTimeOffset? value) => value is null ? NULL : Timestamp(value.Value);

    public static string Guid(Guid value) => "'" + value.ToString("D") + "'";

    public static string Point(double longitude, double latitude) =>
        "ST_Point(" + Coordinate(longitude) + ", " + Coordinate(latitude) + ")";

    /// <summary>A rectangle between two corners, its exterior ring counterclockwise as AmbesaSQL® asks.</summary>
    public static string Rectangle(double westLongitude, double southLatitude, double eastLongitude, double northLatitude)
    {
        string west = Coordinate(westLongitude);
        string south = Coordinate(southLatitude);
        string east = Coordinate(eastLongitude);
        string north = Coordinate(northLatitude);
        string polygon = $"GEOGRAPHY:POLYGON 'POLYGON(({west} {south}, {east} {south}, {east} {north}, {west} {north}, {west} {south}))'";
        return polygon;
    }

    public static string TextArray(IEnumerable<string> values) => "ARRAY[" + string.Join(", ", values.Select(Text)) + "]";

    /// <summary>The keys of the rows an ARRAY relation points to, as a JSON list.</summary>
    public static string KeyList(IEnumerable<int> keys) => "[" + string.Join(", ", keys.Select(key => Integer(key))) + "]";

    public static string Vector(IEnumerable<double> values) =>
        "VECTOR '[" + string.Join(", ", values.Select(value => value.ToString("0.0000", CultureInfo.InvariantCulture))) + "]'";

    public static string Blob(byte[] bytes)
    {
        StringBuilder literal = new StringBuilder(bytes.Length * 2 + 3);
        literal.Append("X'").Append(Convert.ToHexString(bytes)).Append('\'');
        string blobLiteral = literal.ToString();
        return blobLiteral;
    }

    /// <summary>A JSON value, written as it is: AmbesaSQL® reads an object or a list written without quotes in an INSERT.</summary>
    public static string Json(string jsonText) => jsonText;

    /// <summary>A text inside a JSON value written by hand, with its quotes and escapes.</summary>
    public static string JsonText(string value) => JsonSerializer.Serialize(value, JsonTextOptions);

    private static string Coordinate(double degrees) => degrees.ToString("0.000000", CultureInfo.InvariantCulture);
}
