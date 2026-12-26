using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Salto.Api.Infrastructure.Messaging;

public sealed class RabbitMqHealthCheck(IOptions<RabbitMqOptions> options) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var opt = options.Value;
        if (!opt.Enabled)
        {
            return HealthCheckResult.Healthy("RabbitMQ desabilitado.");
        }

        var factory = new ConnectionFactory
        {
            HostName = opt.HostName,
            Port = opt.Port,
            UserName = opt.UserName,
            Password = opt.Password,
            VirtualHost = opt.VirtualHost,
            RequestedConnectionTimeout = TimeSpan.FromSeconds(2)
        };

        try
        {
            await using var connection = await factory.CreateConnectionAsync(cancellationToken).ConfigureAwait(false);
            return connection.IsOpen
                ? HealthCheckResult.Healthy("RabbitMQ conectado.")
                : HealthCheckResult.Degraded("Conexao RabbitMQ nao esta aberta.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Degraded("RabbitMQ indisponivel.", ex);
        }
    }
}
