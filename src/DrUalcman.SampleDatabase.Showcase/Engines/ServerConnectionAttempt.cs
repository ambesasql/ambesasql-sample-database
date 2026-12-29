namespace DrUalcman.SampleDatabase.Showcase.Engines;

public sealed record ServerConnectionAttempt(OpenedEngine? Engine, string? UntrustedCertificateFingerprint, string? FailureMessage)
{
    public bool Connected => Engine is not null;

    public bool AsksToTrustTheCertificate => UntrustedCertificateFingerprint is not null;
}
