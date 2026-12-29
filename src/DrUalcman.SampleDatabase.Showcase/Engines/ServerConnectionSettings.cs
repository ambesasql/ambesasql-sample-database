using System.Globalization;
using System.Text;
using AmbesaSql.Client.ConnectionStrings;

namespace DrUalcman.SampleDatabase.Showcase.Engines;

public sealed record ServerConnectionSettings(string Host, int Port, string Username, string Password, string? Database, string? CertificateFingerprint)
{
    public const int DEFAULT_PORT = 7151;
    public const string APPLICATION_NAME = "DrUalcman.SampleDatabase.Showcase";

    public string Description => $"AmbesaSQL® Server at {Host}:{Port.ToString(CultureInfo.InvariantCulture)} as {Username}";

    public string ToConnectionString()
    {
        StringBuilder connectionString = new StringBuilder();
        AppendPair(connectionString, ConnectionStringKeys.HOST, Host);
        AppendPair(connectionString, ConnectionStringKeys.PORT, Port.ToString(CultureInfo.InvariantCulture));
        AppendPair(connectionString, ConnectionStringKeys.USERNAME, Username);
        AppendPair(connectionString, ConnectionStringKeys.PASSWORD, Password);
        AppendPair(connectionString, ConnectionStringKeys.APPLICATION_NAME, APPLICATION_NAME);
        if (!string.IsNullOrWhiteSpace(Database))
        {
            AppendPair(connectionString, ConnectionStringKeys.DATABASE, Database);
        }
        if (!string.IsNullOrWhiteSpace(CertificateFingerprint))
        {
            AppendPair(connectionString, ConnectionStringKeys.CERTIFICATE_FINGERPRINT, CertificateFingerprint);
        }
        string connectionStringText = connectionString.ToString();
        return connectionStringText;
    }

    private static void AppendPair(StringBuilder connectionString, string key, string value)
    {
        bool needsQuotes = value.IndexOfAny([';', '"', '\'', '=']) >= 0 || value != value.Trim();
        string writtenValue = needsQuotes ? "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : value;
        connectionString.Append(key).Append('=').Append(writtenValue).Append(';');
    }
}
