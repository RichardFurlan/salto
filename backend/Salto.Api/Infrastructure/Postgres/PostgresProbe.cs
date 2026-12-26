using Npgsql;

namespace Salto.Api.Infrastructure.Postgres;

public sealed record PostgresStatus(bool Configured, bool Connected, string Status, string? Error = null);

public sealed class PostgresProbe(
    IConfiguration configuration,
    ILogger<PostgresProbe> logger)
{
    private string? ConnectionString => configuration.GetConnectionString("Postgres");

    public async Task<PostgresStatus> CheckAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            return new PostgresStatus(Configured: false, Connected: false, Status: "not_configured");
        }

        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));

            await using var connection = new NpgsqlConnection(ConnectionString);
            await connection.OpenAsync(timeout.Token).ConfigureAwait(false);

            await using var command = new NpgsqlCommand("select 1", connection)
            {
                CommandTimeout = 5
            };

            await command.ExecuteScalarAsync(timeout.Token).ConfigureAwait(false);
            return new PostgresStatus(Configured: true, Connected: true, Status: "connected");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new PostgresStatus(Configured: true, Connected: false, Status: "timeout");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Falha ao verificar conexao com o PostgreSQL.");
            return new PostgresStatus(Configured: true, Connected: false, Status: "unavailable", Error: ex.GetType().Name);
        }
    }
}
