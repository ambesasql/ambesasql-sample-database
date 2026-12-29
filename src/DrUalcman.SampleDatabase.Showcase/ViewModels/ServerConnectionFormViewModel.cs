using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DrUalcman.SampleDatabase.Showcase.Engines;

namespace DrUalcman.SampleDatabase.Showcase.ViewModels;

public sealed partial class ServerConnectionFormViewModel(Func<OpenedEngine, Task> connected, string defaultPort, string databasePlaceholder)
    : ObservableObject
{
    public const string INVALID_PORT_TEXT = "The port is a number from 1 to 65535 (AmbesaSQL® Server listens on 7151).";
    public const string FINGERPRINT_WRITTEN_TEXT = "The fingerprint is written below: give the password again and connect.";

    [ObservableProperty]
    private string host = "localhost";

    [ObservableProperty]
    private string port = defaultPort;

    [ObservableProperty]
    private string username = ConnectedServer.ADMIN_USER;

    [ObservableProperty]
    private string password = string.Empty;

    [ObservableProperty]
    private string database = string.Empty;

    [ObservableProperty]
    private string certificateFingerprint = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AsksToTrustTheCertificate))]
    private string? untrustedCertificateFingerprint;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFailure))]
    private string? failureMessage;

    [ObservableProperty]
    private bool isConnecting;

    public string DatabasePlaceholder => databasePlaceholder;

    public bool AsksToTrustTheCertificate => UntrustedCertificateFingerprint is not null;

    public bool HasFailure => !string.IsNullOrEmpty(FailureMessage);

    [RelayCommand]
    public async Task ConnectAsync()
    {
        FailureMessage = null;
        UntrustedCertificateFingerprint = null;
        bool portIsValid = int.TryParse(Port, NumberStyles.None, CultureInfo.InvariantCulture, out int portNumber) && portNumber is >= 1 and <= 65535;
        if (!portIsValid)
        {
            FailureMessage = INVALID_PORT_TEXT;
        }
        else
        {
            IsConnecting = true;
            ServerConnectionSettings settings = new ServerConnectionSettings(Host.Trim(), portNumber, Username.Trim(), Password,
                Database.Trim(), CertificateFingerprint.Trim());
            ServerConnectionAttempt attempt = await ServerConnector.ConnectAsync(settings);
            IsConnecting = false;
            Password = string.Empty;
            if (attempt.Engine is not null)
            {
                await connected(attempt.Engine);
            }
            else
            {
                FailureMessage = attempt.FailureMessage;
                UntrustedCertificateFingerprint = attempt.UntrustedCertificateFingerprint;
            }
        }
    }

    [RelayCommand]
    public void TrustTheCertificate()
    {
        if (UntrustedCertificateFingerprint is not null)
        {
            CertificateFingerprint = UntrustedCertificateFingerprint;
            UntrustedCertificateFingerprint = null;
            FailureMessage = FINGERPRINT_WRITTEN_TEXT;
        }
    }
}
