using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Salto.Api.Infrastructure.Redis;

public sealed class RedisHealthCheck(IRedisConnectionFactory factory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (!factory.Enabled)
        {
            return HealthCheckResult.Healthy("Redis desabilitado.");
        }

        var connection = await factory.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        if (connection is not { IsConnected: true })
        {
            return HealthCheckResult.Degraded("Redis indisponivel.");
        }

        try
        {
            var latency = await connection.GetDatabase().PingAsync().ConfigureAwait(false);
            return HealthCheckResult.Healthy($"Redis conectado ({latency.TotalMilliseconds:F0} ms).");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Degraded("Falha ao consultar Redis.", ex);
        }
    }
}
