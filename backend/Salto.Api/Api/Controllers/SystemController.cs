using Microsoft.AspNetCore.Mvc;
using Salto.Api.Infrastructure.Messaging;
using Salto.Api.Infrastructure.Postgres;
using Salto.Api.Infrastructure.Redis;

namespace Salto.Api.Api.Controllers;

/// <summary>
/// Diagnóstico da API e de suas dependências externas.
/// </summary>
[ApiController]
[Route("api")]
[Produces("application/json")]
[Tags("Sistema")]
public sealed class SystemController(
    PostgresProbe postgres,
    IRedisConnectionFactory redis,
    IRabbitMqTopology rabbit) : ControllerBase
{
    /// <summary>Liveness: confirma apenas que o processo está no ar.</summary>
    [HttpGet("health/live")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Live() => Ok(new { status = "live" });

    /// <summary>Readiness: testa PostgreSQL de verdade e reporta Redis/RabbitMQ.</summary>
    /// <response code="200">Todas as dependências obrigatórias estão prontas.</response>
    /// <response code="503">Alguma dependência está indisponível.</response>
    [HttpGet("health/ready")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Ready(CancellationToken cancellationToken)
    {
        var postgresStatus = await postgres.CheckAsync(cancellationToken).ConfigureAwait(false);

        var redisStatus = "disabled";
        if (redis.Enabled)
        {
            var connection = await redis.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
            redisStatus = connection is { IsConnected: true } ? "connected" : "unavailable";
        }

        var rabbitStatus = "disabled";
        if (rabbit.Enabled)
        {
            var topology = await rabbit.EnsureTopologyAsync(cancellationToken).ConfigureAwait(false);
            rabbitStatus = topology.Connected ? "connected" : "unavailable";
        }

        var allReady = postgresStatus.Connected
            && redisStatus is "connected" or "disabled"
            && rabbitStatus is "connected" or "disabled";

        return StatusCode(
            allReady ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable,
            new
            {
                status = allReady ? "ready" : "degraded",
                postgres = new
                {
                    configured = postgresStatus.Configured,
                    connected = postgresStatus.Connected,
                    status = postgresStatus.Status,
                    error = postgresStatus.Error
                },
                redis = new
                {
                    enabled = redis.Enabled,
                    status = redisStatus
                },
                rabbitmq = new
                {
                    enabled = rabbit.Enabled,
                    status = rabbitStatus
                }
            });
    }

    /// <summary>Resumo da aplicação e do estado das dependências.</summary>
    [HttpGet("info")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Info(CancellationToken cancellationToken)
    {
        var postgresStatus = await postgres.CheckAsync(cancellationToken).ConfigureAwait(false);

        return Ok(new
        {
            name = "Salto",
            description = "Encurtador de links para estudo de arquitetura.",
            status = "base",
            components = new
            {
                postgres = postgresStatus.Status,
                redis = redis.Enabled ? "configured" : "disabled",
                rabbitmq = rabbit.Enabled ? "configured" : "disabled"
            }
        });
    }
}
