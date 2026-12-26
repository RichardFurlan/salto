using System.Text.Json;
using System.Threading.Channels;
using Microsoft.Extensions.Options;
using Npgsql;
using NpgsqlTypes;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Salto.Worker;

public sealed class ClickWorker(
    IConfiguration configuration,
    IOptions<RabbitMqSettings> options,
    ILogger<ClickWorker> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly Channel<ReceivedClick> _buffer = Channel.CreateBounded<ReceivedClick>(
        new BoundedChannelOptions(5000)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = false
        });

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (!settings.Enabled)
        {
            logger.LogWarning("RabbitMQ desabilitado; worker de cliques nao sera iniciado.");
            return;
        }

        var connectionString = configuration.GetConnectionString("Postgres");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            logger.LogError("ConnectionStrings__Postgres nao configurada; worker encerrado.");
            return;
        }

        await WaitForSchemaAsync(connectionString, stoppingToken);

        var factory = new ConnectionFactory
        {
            HostName = settings.HostName,
            Port = settings.Port,
            UserName = settings.UserName,
            Password = settings.Password,
            VirtualHost = settings.VirtualHost,
            AutomaticRecoveryEnabled = true
        };

        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        await EnsureTopologyAsync(channel, settings, stoppingToken);
        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: (ushort)Math.Clamp((int)settings.Prefetch, 1, ushort.MaxValue),
            global: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, args) =>
        {
            try
            {
                await _buffer.Writer.WriteAsync(Parse(args), stoppingToken);
            }
            catch (OperationCanceledException)
            {
            }
        };

        var consumerTag = await channel.BasicConsumeAsync(
            queue: settings.Queue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation("Worker conectado. consumindo queue={Queue} prefetch={Prefetch} batch={BatchSize}.", settings.Queue, settings.Prefetch, settings.BatchSize);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var batch = await ReadBatchAsync(settings.BatchSize, stoppingToken);
                if (batch.Count == 0)
                {
                    break;
                }

                await ProcessBatchAsync(batch, connectionString, channel, settings, stoppingToken);
            }
        }
        finally
        {
            _buffer.Writer.TryComplete();
            try { await channel.BasicCancelAsync(consumerTag, cancellationToken: CancellationToken.None); } catch { }
        }
    }

    private async Task WaitForSchemaAsync(string connectionString, CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var connection = new NpgsqlConnection(connectionString);
                await connection.OpenAsync(stoppingToken);

                await using var command = new NpgsqlCommand(
                    "select to_regclass('public.clicks') is not null and to_regclass('public.links') is not null",
                    connection);

                var exists = (bool)(await command.ExecuteScalarAsync(stoppingToken) ?? false);
                if (exists)
                {
                    logger.LogInformation("Schema do PostgreSQL pronto.");
                    return;
                }

                logger.LogWarning("Aguardando migrations do PostgreSQL.");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "PostgreSQL indisponivel para o worker. Tentando novamente em 3 segundos.");
            }

            await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
        }
    }

    private static async Task EnsureTopologyAsync(IChannel channel, RabbitMqSettings settings, CancellationToken cancellationToken)
    {
        await channel.ExchangeDeclareAsync(exchange: settings.DeadLetterExchange, type: ExchangeType.Fanout, durable: true, autoDelete: false, arguments: null, cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync(queue: settings.DeadLetterQueue, durable: true, exclusive: false, autoDelete: false, arguments: null, cancellationToken: cancellationToken);
        await channel.QueueBindAsync(queue: settings.DeadLetterQueue, exchange: settings.DeadLetterExchange, routingKey: string.Empty, arguments: null, cancellationToken: cancellationToken);
        await channel.ExchangeDeclareAsync(exchange: settings.Exchange, type: ExchangeType.Direct, durable: true, autoDelete: false, arguments: null, cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync(queue: settings.Queue, durable: true, exclusive: false, autoDelete: false, arguments: new Dictionary<string, object?> { ["x-dead-letter-exchange"] = settings.DeadLetterExchange }, cancellationToken: cancellationToken);
        await channel.QueueBindAsync(queue: settings.Queue, exchange: settings.Exchange, routingKey: settings.Queue, arguments: null, cancellationToken: cancellationToken);

        // result exchange for realtime stats
        await channel.ExchangeDeclareAsync(settings.ResultExchange, ExchangeType.Direct, durable: true, autoDelete: false, arguments: null, cancellationToken: cancellationToken);
    }

    private async Task<List<ReceivedClick>> ReadBatchAsync(int batchSize, CancellationToken stoppingToken)
    {
        var batch = new List<ReceivedClick>(batchSize);
        if (!await _buffer.Reader.WaitToReadAsync(stoppingToken))
        {
            return batch;
        }

        while (batch.Count < batchSize && _buffer.Reader.TryRead(out var item))
        {
            batch.Add(item);
        }

        if (batch.Count == 0)
        {
            return batch;
        }

        var deadline = DateTimeOffset.UtcNow.AddSeconds(1);
        while (batch.Count < batchSize)
        {
            var remaining = deadline - DateTimeOffset.UtcNow;
            if (remaining <= TimeSpan.Zero) break;

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            timeout.CancelAfter(remaining);

            try
            {
                if (!await _buffer.Reader.WaitToReadAsync(timeout.Token)) break;
            }
            catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
            {
                break;
            }

            while (batch.Count < batchSize && _buffer.Reader.TryRead(out var item))
            {
                batch.Add(item);
            }
        }

        return batch;
    }

    private async Task ProcessBatchAsync(List<ReceivedClick> batch, string connectionString, IChannel channel, RabbitMqSettings settings, CancellationToken stoppingToken)
    {
        var valid = batch.Where(x => x.Click is not null).ToList();
        var invalid = batch.Where(x => x.Click is null).ToList();

        foreach (var item in invalid)
        {
            logger.LogWarning("Mensagem invalida enviada para a DLQ: {Error}", item.Error);
            await SafeNackAsync(channel, item.DeliveryTag, requeue: false);
        }

        if (valid.Count == 0) return;

        try
        {
            var updated = await InsertClicksAsync(connectionString, valid, stoppingToken);
            foreach (var item in valid)
            {
                await SafeAckAsync(channel, item.DeliveryTag);
            }

            foreach (var stat in updated)
            {
                await PublishStatsAsync(channel, settings, stat, stoppingToken);
            }

            logger.LogInformation("Lote processado: {Received} recebidos, {Inserted} novos cliques.", valid.Count, updated.Sum(x => x.Inserted));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Falha ao gravar lote de cliques. Mensagens serao reentregues.");
            foreach (var item in valid)
            {
                await SafeNackAsync(channel, item.DeliveryTag, requeue: true);
            }
            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }

    private static async Task<List<UpdatedStat>> InsertClicksAsync(string connectionString, List<ReceivedClick> items, CancellationToken cancellationToken)
    {
        var clicks = items.Select(x => x.Click!).ToList();

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        await using var insert = new NpgsqlCommand(
            """
            INSERT INTO clicks (click_id, link_code, clicked_at, referrer, user_agent, country)
            SELECT id, code, clicked_at, referrer, user_agent, country
            FROM unnest(
                @ids::uuid[],
                @codes::text[],
                @times::timestamptz[],
                @referrers::text[],
                @user_agents::text[],
                @countries::text[]
            ) AS t(id, code, clicked_at, referrer, user_agent, country)
            ON CONFLICT (click_id) DO NOTHING
            RETURNING link_code;
            """,
            connection,
            transaction);

        insert.Parameters.Add(new NpgsqlParameter("ids", NpgsqlDbType.Array | NpgsqlDbType.Uuid) { Value = clicks.Select(x => x.ClickId).ToArray() });
        insert.Parameters.Add(new NpgsqlParameter("codes", NpgsqlDbType.Array | NpgsqlDbType.Text) { Value = clicks.Select(x => x.LinkCode).ToArray() });
        insert.Parameters.Add(new NpgsqlParameter("times", NpgsqlDbType.Array | NpgsqlDbType.TimestampTz) { Value = clicks.Select(x => x.ClickedAt).ToArray() });
        insert.Parameters.Add(new NpgsqlParameter("referrers", NpgsqlDbType.Array | NpgsqlDbType.Text) { Value = clicks.Select(x => x.Referrer).ToArray() });
        insert.Parameters.Add(new NpgsqlParameter("user_agents", NpgsqlDbType.Array | NpgsqlDbType.Text) { Value = clicks.Select(x => x.UserAgent).ToArray() });
        insert.Parameters.Add(new NpgsqlParameter("countries", NpgsqlDbType.Array | NpgsqlDbType.Text) { Value = clicks.Select(x => x.Country).ToArray() });

        var insertedByCode = new Dictionary<string, int>(StringComparer.Ordinal);
        await using (var reader = await insert.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                var code = reader.GetString(0);
                insertedByCode[code] = insertedByCode.GetValueOrDefault(code) + 1;
            }
        }

        var updated = new List<UpdatedStat>();
        foreach (var (code, count) in insertedByCode)
        {
            await using var stats = new NpgsqlCommand(
                """
                INSERT INTO link_stats (link_code, total_clicks, updated_at)
                SELECT @code, @count, now()
                WHERE EXISTS (SELECT 1 FROM links WHERE code = @code)
                ON CONFLICT (link_code) DO UPDATE
                SET total_clicks = link_stats.total_clicks + EXCLUDED.total_clicks,
                    updated_at = now()
                RETURNING total_clicks;
                """,
                connection,
                transaction);

            stats.Parameters.AddWithValue("code", code);
            stats.Parameters.AddWithValue("count", count);
            var total = (long?)await stats.ExecuteScalarAsync(cancellationToken);

            Guid? userId = null;
            await using (var owner = new NpgsqlCommand("select user_id from links where code = @code", connection, transaction))
            {
                owner.Parameters.AddWithValue("code", code);
                var value = await owner.ExecuteScalarAsync(cancellationToken);
                if (value is Guid g) userId = g;
            }

            if (total.HasValue && userId.HasValue)
            {
                updated.Add(new UpdatedStat(userId.Value, code, total.Value, count));
            }
        }

        await transaction.CommitAsync(cancellationToken);
        return updated;
    }

    private static async Task PublishStatsAsync(IChannel channel, RabbitMqSettings settings, UpdatedStat stat, CancellationToken ct)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(new
        {
            userId = stat.UserId,
            code = stat.Code,
            totalClicks = stat.TotalClicks,
            updatedAt = DateTimeOffset.UtcNow
        }, JsonOptions);

        var props = new BasicProperties { Persistent = true, ContentType = "application/json", Type = "salto.link.stats.v1", Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds()) };
        await channel.BasicPublishAsync(exchange: settings.ResultExchange, routingKey: settings.ResultStatsRoutingKey, mandatory: false, basicProperties: props, body: body, cancellationToken: ct).ConfigureAwait(false);
    }

    private ReceivedClick Parse(BasicDeliverEventArgs args)
    {
        try
        {
            var click = JsonSerializer.Deserialize<ClickEvent>(args.Body.Span, JsonOptions);
            return click is null
                ? new ReceivedClick(args.DeliveryTag, null, "Payload vazio.")
                : new ReceivedClick(args.DeliveryTag, click, null);
        }
        catch (Exception ex)
        {
            return new ReceivedClick(args.DeliveryTag, null, ex.GetType().Name);
        }
    }

    private async Task SafeAckAsync(IChannel channel, ulong deliveryTag)
    {
        try { await channel.BasicAckAsync(deliveryTag, multiple: false); }
        catch (Exception ex) { logger.LogWarning(ex, "Falha ao confirmar mensagem {DeliveryTag}.", deliveryTag); }
    }

    private async Task SafeNackAsync(IChannel channel, ulong deliveryTag, bool requeue)
    {
        try { await channel.BasicNackAsync(deliveryTag, multiple: false, requeue: requeue); }
        catch (Exception ex) { logger.LogWarning(ex, "Falha ao rejeitar mensagem {DeliveryTag}.", deliveryTag); }
    }

    private sealed record ReceivedClick(ulong DeliveryTag, ClickEvent? Click, string? Error);
    private sealed record UpdatedStat(Guid UserId, string Code, long TotalClicks, int Inserted);
}
