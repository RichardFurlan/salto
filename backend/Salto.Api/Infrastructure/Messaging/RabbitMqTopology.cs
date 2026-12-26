using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Salto.Api.Infrastructure.Messaging;

public interface IRabbitMqTopology
{
    bool Enabled { get; }
    Task<TopologyStatus> EnsureTopologyAsync(CancellationToken cancellationToken = default);
}

public sealed record TopologyStatus(bool Configured, bool Connected, string? Error = null);

public sealed class RabbitMqTopology(
    IOptions<RabbitMqOptions> options,
    ILogger<RabbitMqTopology> logger) : IRabbitMqTopology
{
    public bool Enabled => options.Value.Enabled;

    public async Task<TopologyStatus> EnsureTopologyAsync(CancellationToken cancellationToken = default)
    {
        var opt = options.Value;
        if (!opt.Enabled)
        {
            return new TopologyStatus(Configured: false, Connected: false);
        }

        var factory = new ConnectionFactory
        {
            HostName = opt.HostName,
            Port = opt.Port,
            UserName = opt.UserName,
            Password = opt.Password,
            VirtualHost = opt.VirtualHost,
            AutomaticRecoveryEnabled = true
        };

        try
        {
            await using var connection = await factory.CreateConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken).ConfigureAwait(false);

            // Clicks (existing)
            await DeclareDirectQueueAsync(channel, opt.Exchange, opt.Queue, opt.DeadLetterExchange, opt.DeadLetterQueue, cancellationToken).ConfigureAwait(false);

            // Link creation command
            await DeclareDirectQueueAsync(channel, opt.CreateExchange, opt.CreateQueue, opt.CreateDeadLetterExchange, opt.CreateDeadLetterQueue, cancellationToken).ConfigureAwait(false);

            // Results exchange (API binds its own queue)
            await channel.ExchangeDeclareAsync(opt.ResultExchange, ExchangeType.Direct, durable: true, autoDelete: false, arguments: null, cancellationToken: cancellationToken).ConfigureAwait(false);
            await channel.QueueDeclareAsync(opt.ResultQueue, durable: true, exclusive: false, autoDelete: false, arguments: null, cancellationToken: cancellationToken).ConfigureAwait(false);
            await channel.QueueBindAsync(opt.ResultQueue, opt.ResultExchange, opt.ResultCreatedRoutingKey, cancellationToken: cancellationToken).ConfigureAwait(false);
            await channel.QueueBindAsync(opt.ResultQueue, opt.ResultExchange, opt.ResultFailedRoutingKey, cancellationToken: cancellationToken).ConfigureAwait(false);
            await channel.QueueBindAsync(opt.ResultQueue, opt.ResultExchange, opt.ResultStatsRoutingKey, cancellationToken: cancellationToken).ConfigureAwait(false);

            logger.LogInformation("Topologia RabbitMQ garantida.");
            return new TopologyStatus(Configured: true, Connected: true);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Nao foi possivel garantir a topologia do RabbitMQ.");
            return new TopologyStatus(Configured: true, Connected: false, Error: ex.GetType().Name);
        }
    }

    private static async Task DeclareDirectQueueAsync(IChannel channel, string exchange, string queue, string dlx, string dlq, CancellationToken ct)
    {
        await channel.ExchangeDeclareAsync(exchange: dlx, type: ExchangeType.Fanout, durable: true, autoDelete: false, arguments: null, cancellationToken: ct).ConfigureAwait(false);
        await channel.QueueDeclareAsync(queue: dlq, durable: true, exclusive: false, autoDelete: false, arguments: null, cancellationToken: ct).ConfigureAwait(false);
        await channel.QueueBindAsync(queue: dlq, exchange: dlx, routingKey: string.Empty, cancellationToken: ct).ConfigureAwait(false);

        await channel.ExchangeDeclareAsync(exchange: exchange, type: ExchangeType.Direct, durable: true, autoDelete: false, arguments: null, cancellationToken: ct).ConfigureAwait(false);
        var queueArgs = new Dictionary<string, object?> { ["x-dead-letter-exchange"] = dlx };
        await channel.QueueDeclareAsync(queue: queue, durable: true, exclusive: false, autoDelete: false, arguments: queueArgs, cancellationToken: ct).ConfigureAwait(false);
        await channel.QueueBindAsync(queue: queue, exchange: exchange, routingKey: queue, cancellationToken: ct).ConfigureAwait(false);
    }
}
