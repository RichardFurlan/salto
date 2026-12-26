using System.Text.Json;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Salto.Api.Application.Abstractions.Messaging;

namespace Salto.Api.Infrastructure.Messaging;

public sealed class LinkCreationPublisher(IOptions<RabbitMqOptions> options, ILogger<LinkCreationPublisher> logger)
    : RabbitPublisherBase(options, logger), ILinkCreationPublisher
{
    public Task<bool> PublishAsync(CreateLinkCommandMessage message, CancellationToken cancellationToken = default)
        => PublishJsonAsync(options.Value.CreateExchange, options.Value.CreateQueue, message.RequestId.ToString(), "salto.link.create.v1", message, cancellationToken);
}

public sealed class LinkResultPublisher(IOptions<RabbitMqOptions> options, ILogger<LinkResultPublisher> logger)
    : RabbitPublisherBase(options, logger), ILinkResultPublisher
{
    public Task<bool> PublishCreatedAsync(LinkCreatedResultMessage message, CancellationToken cancellationToken = default)
        => PublishJsonAsync(options.Value.ResultExchange, options.Value.ResultCreatedRoutingKey, message.RequestId.ToString(), "salto.link.created.v1", message, cancellationToken);

    public Task<bool> PublishFailedAsync(LinkCreationFailedResultMessage message, CancellationToken cancellationToken = default)
        => PublishJsonAsync(options.Value.ResultExchange, options.Value.ResultFailedRoutingKey, message.RequestId.ToString(), "salto.link.failed.v1", message, cancellationToken);

    public Task<bool> PublishStatsUpdatedAsync(LinkStatsUpdatedMessage message, CancellationToken cancellationToken = default)
        => PublishJsonAsync(options.Value.ResultExchange, options.Value.ResultStatsRoutingKey, message.Code, "salto.link.stats.v1", message, cancellationToken);
}

public abstract class RabbitPublisherBase(IOptions<RabbitMqOptions> options, ILogger logger) : IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IConnection? _connection;
    private IChannel? _channel;

    public bool Enabled => options.Value.Enabled;

    protected async Task<bool> PublishJsonAsync<T>(string exchange, string routingKey, string messageId, string type, T message, CancellationToken cancellationToken)
    {
        var opt = options.Value;
        if (!opt.Enabled) return false;
        try
        {
            var channel = await GetOrCreateChannelAsync(opt, cancellationToken).ConfigureAwait(false);
            if (channel is null) return false;

            var body = JsonSerializer.SerializeToUtf8Bytes(message, JsonOptions);
            var props = new BasicProperties { Persistent = true, ContentType = "application/json", MessageId = messageId, Type = type, Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds()) };
            await channel.BasicPublishAsync(exchange: exchange, routingKey: routingKey, mandatory: false, basicProperties: props, body: body, cancellationToken: cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Falha ao publicar mensagem RabbitMQ. type={Type} id={MessageId}", type, messageId);
            await ResetChannelAsync().ConfigureAwait(false);
            return false;
        }
    }

    private async Task<IChannel?> GetOrCreateChannelAsync(RabbitMqOptions opt, CancellationToken cancellationToken)
    {
        if (_channel is { IsOpen: true }) return _channel;
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_channel is { IsOpen: true }) return _channel;
            await DisposeChannelUnsafeAsync().ConfigureAwait(false);
            var factory = new ConnectionFactory { HostName = opt.HostName, Port = opt.Port, UserName = opt.UserName, Password = opt.Password, VirtualHost = opt.VirtualHost, AutomaticRecoveryEnabled = true };
            _connection = await factory.CreateConnectionAsync(cancellationToken).ConfigureAwait(false);
            _channel = await _connection.CreateChannelAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
            return _channel;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Nao foi possivel abrir canal no RabbitMQ.");
            await DisposeChannelUnsafeAsync().ConfigureAwait(false);
            return null;
        }
        finally { _gate.Release(); }
    }

    private async Task ResetChannelAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try { await DisposeChannelUnsafeAsync().ConfigureAwait(false); }
        finally { _gate.Release(); }
    }

    private async Task DisposeChannelUnsafeAsync()
    {
        if (_channel is not null)
        {
            try { await _channel.CloseAsync().ConfigureAwait(false); } catch { }
            await _channel.DisposeAsync().ConfigureAwait(false);
            _channel = null;
        }
        if (_connection is not null)
        {
            try { await _connection.CloseAsync().ConfigureAwait(false); } catch { }
            await _connection.DisposeAsync().ConfigureAwait(false);
            _connection = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await ResetChannelAsync().ConfigureAwait(false);
        _gate.Dispose();
    }
}
