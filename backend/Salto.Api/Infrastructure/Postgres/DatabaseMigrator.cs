using Microsoft.EntityFrameworkCore;

namespace Salto.Api.Infrastructure.Postgres;

public sealed class DatabaseMigrator(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<DatabaseMigrator> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(configuration.GetConnectionString("Postgres")))
        {
            logger.LogWarning("PostgreSQL nao configurado. A migration inicial nao sera aplicada.");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<SaltoDbContext>();
                await db.Database.MigrateAsync(stoppingToken).ConfigureAwait(false);
                logger.LogInformation("Migrations do PostgreSQL aplicadas.");
                return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Falha ao aplicar migrations. Tentando novamente em 3 segundos.");
                await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken).ConfigureAwait(false);
            }
        }
    }
}
