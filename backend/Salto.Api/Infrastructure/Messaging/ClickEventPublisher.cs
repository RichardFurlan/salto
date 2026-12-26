using System.Text.Json;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Salto.Api.Application.Abstractions.Messaging;

namespace Salto.Api.Infrastructure.Messaging;

public sealed class ClickEventPublisher(
    IOptions<RabbitMqOptions> options,
    ILogger<ClickEventPublisher> logger) : IClickEventPublisher, IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private IConnection? _connection;
    private IChannel? _channel;

    public bool Enabled => options.Value.Enabled;

    public async Task<bool> PublishAsync(ClickEvent clickEvent, CancellationToken cancellationToken = default)
    {
        var opt = options.Value;
        if (!opt.Enabled)
        {
            return false;
        }

        try
        {
            var channel = await GetOrCreateChannelAsync(opt, cancellationToken).ConfigureAwait(false);
            if (channel is null)
            {
                // RabbitMQ indisponivel: o redirect deve continuar (decisao documentada no README).
                logger.LogWarning("Clique nao publicado (RabbitMQ indisponivel). clickId={ClickId} code={Code}", clickEvent.ClickId, clickEvent.LinkCode);
                return false;
            }

            var body = JsonSerializer.SerializeToUtf8Bytes(clickEvent, JsonOptions);
            var props = new BasicProperties
            {
                Persistent = true,
                ContentType = "application/json",
                MessageId = clickEvent.ClickId.ToString(),
                Timestamp = new AmqpTimestamp(clickEvent.ClickedAt.ToUnixTimeSeconds()),
                Type = "salto.click.v1"
            };

            await channel.BasicPublishAsync(
                exchange: opt.Exchange,
                routingKey: opt.Queue,
                mandatory: false,
                basicProperties: props,
                body: body,
                cancellationToken: cancellationToken).ConfigureAwait(false);

            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Falha ao publicar clique. clickId={ClickId} code={Code}", clickEvent.ClickId, clickEvent.LinkCode);
            await ResetChannelAsync().ConfigureAwait(false);
            return false;
        }
    }

    private async Task<IChannel?> GetOrCreateChannelAsync(RabbitMqOptions opt, CancellationToken cancellationToken)
    {
        if (_channel is { IsOpen: true })
        {
            return _channel;
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_channel is { IsOpen: true })
            {
                return _channel;
            }

            await DisposeChannelUnsafeAsync().ConfigureAwait(false);

            var factory = new ConnectionFactory
            {
                HostName = opt.HostName,
                Port = opt.Port,
                UserName = opt.UserName,
                Password = opt.Password,
                VirtualHost = opt.VirtualHost,
                AutomaticRecoveryEnabled = true
            };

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
        finally
        {
            _gate.Release();
        }
    }

    private async Task ResetChannelAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            await DisposeChannelUnsafeAsync().ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task DisposeChannelUnsafeAsync()
    {
        if (_channel is not null)
        {
            try { await _channel.CloseAsync().ConfigureAwait(false); } catch { /* best effort */ }
            await _channel.DisposeAsync().ConfigureAwait(false);
            _channel = null;
        }

        if (_connection is not null)
        {
            try { await _connection.CloseAsync().ConfigureAwait(false); } catch { /* best effort */ }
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
