using System.Globalization;

namespace DrUalcman.SampleDatabase.Showcase.Engines;

public sealed record ConnectedServer(string Host, int Port, string Username, string? CertificateFingerprint)
{
    public const string ADMIN_USER = "dominus";

    public bool IsDominus => string.Equals(Username, ADMIN_USER, StringComparison.OrdinalIgnoreCase);

    public string Address => $"{Host}:{Port.ToString(CultureInfo.InvariantCulture)}";

    public static ConnectedServer Of(ServerConnectionSettings settings)
    {
        string? fingerprint = string.IsNullOrWhiteSpace(settings.CertificateFingerprint) ? null : settings.CertificateFingerprint;
        ConnectedServer connectedServer = new ConnectedServer(settings.Host, settings.Port, settings.Username, fingerprint);
        return connectedServer;
    }
}
