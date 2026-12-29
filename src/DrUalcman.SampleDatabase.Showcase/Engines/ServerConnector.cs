using AmbesaSql.Client;
using AmbesaSql.Entities.Exceptions;
using AmbesaSql.Entities.Interfaces.SQL;

namespace DrUalcman.SampleDatabase.Showcase.Engines;

public static class ServerConnector
{
    public static async Task<ServerConnectionAttempt> ConnectAsync(ServerConnectionSettings settings)
    {
        ServerConnectionAttempt attempt;
        AmbesaSqlClient? client = null;
        try
        {
            client = new AmbesaSqlClient(settings.ToConnectionString());
            await using (IDatabaseSession session = await client.OpenAsync())
            {
                await session.ExecuteAsync("SELECT EDITION FROM INFORMATION_SCHEMA.LICENSE");
            }
            attempt = new ServerConnectionAttempt(new OpenedEngine(EngineMode.AmbesaSqlServer, client, settings.Description, client, null,
                ConnectedServer.Of(settings)), null, null);
        }
        catch (UntrustedCertificateException untrustedCertificate)
        {
            await DisposeIfCreatedAsync(client);
            attempt = new ServerConnectionAttempt(null, untrustedCertificate.Fingerprint, untrustedCertificate.Message);
        }
        catch (AmbesaSqlException engineError)
        {
            await DisposeIfCreatedAsync(client);
            attempt = new ServerConnectionAttempt(null, null, engineError.Message);
        }
        return attempt;
    }

    private static async Task DisposeIfCreatedAsync(AmbesaSqlClient? client)
    {
        if (client is not null)
        {
            await client.DisposeAsync();
        }
    }
}
