using System.Globalization;
using DrUalcman.SampleDatabase.Showcase.Engines;
using DrUalcman.SampleDatabase.Showcase.ViewModels;

namespace DrUalcman.SampleDatabase.Showcase.Tests;

public sealed record TestServer(string Host, int Port, string DominusPassword)
{
    public const string STORE_SERVER_VARIABLE = "DRUALCMAN_SERVER";
    public const string STORE_SERVER_PASSWORD_VARIABLE = "DRUALCMAN_SERVER_PASSWORD";
    public const string HEADQUARTERS_SERVER_VARIABLE = "DRUALCMAN_SECOND_SERVER";
    public const string HEADQUARTERS_SERVER_PASSWORD_VARIABLE = "DRUALCMAN_SECOND_SERVER_PASSWORD";

    public static TestServer OfStore => From(STORE_SERVER_VARIABLE, STORE_SERVER_PASSWORD_VARIABLE);

    public static TestServer OfHeadquarters => From(HEADQUARTERS_SERVER_VARIABLE, HEADQUARTERS_SERVER_PASSWORD_VARIABLE);

    public string Address => $"{Host}:{Port.ToString(CultureInfo.InvariantCulture)}";

    public void WriteIn(ServerConnectionFormViewModel form, string username, string password, string database = "")
    {
        form.Host = Host;
        form.Port = Port.ToString(CultureInfo.InvariantCulture);
        form.Username = username;
        form.Password = password;
        form.Database = database;
    }

    public async Task<OpenedEngine> ConnectTrustingItsCertificateAsync(string? username = null, string? password = null, string database = "")
    {
        OpenedEngine? engine = null;
        ServerConnectionFormViewModel form = new ServerConnectionFormViewModel(opened =>
        {
            engine = opened;
            return Task.CompletedTask;
        }, "7151", string.Empty);
        WriteIn(form, username ?? ConnectedServer.ADMIN_USER, password ?? DominusPassword, database);
        await form.ConnectAsync();
        if (form.AsksToTrustTheCertificate)
        {
            form.TrustTheCertificate();
            form.Password = password ?? DominusPassword;
            await form.ConnectAsync();
        }
        return engine ?? throw new InvalidOperationException($"{Address} did not accept the connection: {form.FailureMessage}");
    }

    private static TestServer From(string addressVariable, string passwordVariable)
    {
        string address = Environment.GetEnvironmentVariable(addressVariable) ?? throw new InvalidOperationException($"Set {addressVariable}.");
        int separator = address.LastIndexOf(':');
        TestServer server = new TestServer(address[..separator], int.Parse(address[(separator + 1)..], CultureInfo.InvariantCulture),
            Environment.GetEnvironmentVariable(passwordVariable) ?? string.Empty);
        return server;
    }
}
