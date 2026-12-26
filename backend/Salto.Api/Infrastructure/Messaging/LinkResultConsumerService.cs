using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Salto.Api.Api.Hubs;
using Salto.Api.Application.Abstractions.Messaging;
using Salto.Api.Infrastructure.Messaging;

namespace Salto.Api.Infrastructure.Messaging;

public sealed class LinkResultConsumerService(
    IOptions<RabbitMqOptions> options,
    IRabbitMqTopology topology,
    IHubContext<LinksHub> hub,
    ILogger<LinkResultConsumerService> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var opt = options.Value;
        if (!opt.Enabled) return;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await topology.EnsureTopologyAsync(stoppingToken).ConfigureAwait(false);
                var factory = new ConnectionFactory
                {
                    HostName = opt.HostName,
                    Port = opt.Port,
                    UserName = opt.UserName,
                    Password = opt.Password,
                    VirtualHost = opt.VirtualHost,
                    AutomaticRecoveryEnabled = true
                };

                await using var connection = await factory.CreateConnectionAsync(stoppingToken).ConfigureAwait(false);
                await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken).ConfigureAwait(false);
                await channel.BasicQosAsync(0, 100, false, stoppingToken).ConfigureAwait(false);

                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += async (_, args) =>
                {
                    try
                    {
                        await HandleAsync(args, stoppingToken).ConfigureAwait(false);
                        await channel.BasicAckAsync(args.DeliveryTag, false).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarning(ex, "Falha ao processar resultado de link.");
                        await channel.BasicNackAsync(args.DeliveryTag, false, requeue: false).ConfigureAwait(false);
                    }
                };

                await channel.BasicConsumeAsync(opt.ResultQueue, autoAck: false, consumer: consumer, cancellationToken: stoppingToken).ConfigureAwait(false);
                logger.LogInformation("Consumidor de resultados SignalR ativo. queue={Queue}", opt.ResultQueue);

                await Task.Delay(Timeout.Infinite, stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Consumidor de resultados indisponível. Tentando novamente em 3s.");
                await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken).ConfigureAwait(false);
            }
        }
    }

    private async Task HandleAsync(BasicDeliverEventArgs args, CancellationToken ct)
    {
        var type = args.BasicProperties.Type ?? string.Empty;
        switch (type)
        {
            case "salto.link.created.v1":
            {
                var msg = JsonSerializer.Deserialize<LinkCreatedResultMessage>(args.Body.Span, JsonOptions);
                if (msg is null) return;
                await hub.Clients.Group(LinksHub.Group(msg.UserId.ToString()))
                    .SendAsync("linkCreated", new
                    {
                        requestId = msg.RequestId,
                        code = msg.Code,
                        longUrl = msg.LongUrl,
                        shortUrl = msg.ShortUrl,
                        status = "active",
                        createdAt = msg.CreatedAt
                    }, ct).ConfigureAwait(false);
                break;
            }
            case "salto.link.failed.v1":
            {
                var msg = JsonSerializer.Deserialize<LinkCreationFailedResultMessage>(args.Body.Span, JsonOptions);
                if (msg is null) return;
                await hub.Clients.Group(LinksHub.Group(msg.UserId.ToString()))
                    .SendAsync("linkCreationFailed", new
                    {
                        requestId = msg.RequestId,
                        longUrl = msg.LongUrl,
                        status = "failed",
                        reason = msg.Reason,
                        failedAt = msg.FailedAt
                    }, ct).ConfigureAwait(false);
                break;
            }
            case "salto.link.stats.v1":
            {
                var msg = JsonSerializer.Deserialize<LinkStatsUpdatedMessage>(args.Body.Span, JsonOptions);
                if (msg is null) return;
                await hub.Clients.Group(LinksHub.Group(msg.UserId.ToString()))
                    .SendAsync("linkStatsUpdated", new
                    {
                        code = msg.Code,
                        totalClicks = msg.TotalClicks,
                        updatedAt = msg.UpdatedAt
                    }, ct).ConfigureAwait(false);
                break;
            }
            default:
                logger.LogDebug("Mensagem de resultado ignorada. type={Type}", type);
                break;
        }
    }
}
