using System.Text.Json;
using Microsoft.Extensions.Options;
using Npgsql;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Salto.Worker;

/// <summary>
/// Consome comandos de criação de link. Valida, cria no Postgres (idempotente por requestId) e publica resultado.
/// </summary>
public sealed class LinkCreationWorker(
    IConfiguration configuration,
    IOptions<RabbitMqSettings> options,
    IOptions<WorkerOptions> workerOptions,
    ILogger<LinkCreationWorker> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (!settings.Enabled) return;

        var connectionString = configuration.GetConnectionString("Postgres");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            logger.LogError("ConnectionStrings__Postgres não configurada; worker de criação encerrado.");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var factory = new ConnectionFactory
                {
                    HostName = settings.HostName,
                    Port = settings.Port,
                    UserName = settings.UserName,
                    Password = settings.Password,
                    VirtualHost = settings.VirtualHost,
                    AutomaticRecoveryEnabled = true
                };

                await using var connection = await factory.CreateConnectionAsync(stoppingToken).ConfigureAwait(false);
                await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken).ConfigureAwait(false);
                await EnsureTopologyAsync(channel, settings, stoppingToken).ConfigureAwait(false);
                await channel.BasicQosAsync(0, (ushort)Math.Clamp((int)settings.Prefetch, 1, 500), false, stoppingToken).ConfigureAwait(false);

                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += async (_, args) =>
                {
                    try
                    {
                        await HandleAsync(args, channel, connectionString, settings, stoppingToken).ConfigureAwait(false);
                        await channel.BasicAckAsync(args.DeliveryTag, false).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarning(ex, "Falha ao processar criação de link. Enviando para DLQ.");
                        await channel.BasicNackAsync(args.DeliveryTag, false, requeue: false).ConfigureAwait(false);
                    }
                };

                await channel.BasicConsumeAsync(settings.CreateQueue, autoAck: false, consumer: consumer, cancellationToken: stoppingToken).ConfigureAwait(false);
                logger.LogInformation("Worker de criação consumindo queue={Queue}", settings.CreateQueue);
                await Task.Delay(Timeout.Infinite, stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Worker de criação indisponível. Tentando novamente em 3s.");
                await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken).ConfigureAwait(false);
            }
        }
    }

    private async Task HandleAsync(BasicDeliverEventArgs args, IChannel channel, string connectionString, RabbitMqSettings settings, CancellationToken ct)
    {
        var message = JsonSerializer.Deserialize<CreateLinkCommandMessage>(args.Body.Span, JsonOptions);
        if (message is null)
        {
            logger.LogWarning("Mensagem de criação inválida (payload nulo).");
            return;
        }

        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync(ct).ConfigureAwait(false);

        var existing = await GetRequestStateAsync(conn, message.RequestId, ct).ConfigureAwait(false);
        if (existing is not null)
        {
            if (existing.Status == "Completed" && existing.Code is not null)
            {
                await PublishCreatedAsync(channel, settings, new LinkCreatedResultMessage(message.RequestId, message.UserId, existing.Code, existing.LongUrl, BuildShortUrl(existing.Code), existing.UpdatedAt), ct).ConfigureAwait(false);
                return;
            }
            if (existing.Status == "Failed")
            {
                await PublishFailedAsync(channel, settings, new LinkCreationFailedResultMessage(message.RequestId, message.UserId, existing.LongUrl, existing.Error ?? "Falha ao criar link.", existing.UpdatedAt), ct).ConfigureAwait(false);
                return;
            }
        }
        else
        {
            await EnsureRequestAsync(conn, message, ct).ConfigureAwait(false);
        }

        var validationError = ValidateUrl(message.LongUrl);
        if (validationError is not null)
        {
            await MarkFailedAsync(conn, message.RequestId, validationError, ct).ConfigureAwait(false);
            await PublishFailedAsync(channel, settings, new LinkCreationFailedResultMessage(message.RequestId, message.UserId, message.LongUrl, validationError, DateTimeOffset.UtcNow), ct).ConfigureAwait(false);
            return;
        }

        var code = await CreateLinkAsync(conn, message, ct).ConfigureAwait(false);
        if (code is null)
        {
            const string err = "Não foi possível gerar um código único. Tente novamente.";
            await MarkFailedAsync(conn, message.RequestId, err, ct).ConfigureAwait(false);
            await PublishFailedAsync(channel, settings, new LinkCreationFailedResultMessage(message.RequestId, message.UserId, message.LongUrl, err, DateTimeOffset.UtcNow), ct).ConfigureAwait(false);
            return;
        }

        await PublishCreatedAsync(channel, settings, new LinkCreatedResultMessage(message.RequestId, message.UserId, code, message.LongUrl.Trim(), BuildShortUrl(code), DateTimeOffset.UtcNow), ct).ConfigureAwait(false);
    }

    private static string? ValidateUrl(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "Informe uma URL.";
        var candidate = raw.Trim();
        if (candidate.Length > 2048) return "A URL deve ter no máximo 2048 caracteres.";
        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri)) return "A URL informada não é válida.";
        if (uri.Scheme is not ("http" or "https")) return "Apenas URLs http e https são aceitas.";
        if (string.IsNullOrWhiteSpace(uri.Host)) return "A URL precisa ter um host válido.";
        if (!string.IsNullOrEmpty(uri.UserInfo)) return "A URL não pode conter usuário ou senha.";
        return null;
    }

    private static async Task<RequestState?> GetRequestStateAsync(NpgsqlConnection conn, Guid requestId, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand("select status, code, long_url, coalesce(error_message,''), updated_at from link_requests where id = @id", conn);
        cmd.Parameters.AddWithValue("id", requestId);
        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        if (!await reader.ReadAsync(ct).ConfigureAwait(false)) return null;
        return new RequestState(reader.GetString(0), reader.IsDBNull(1) ? null : reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetFieldValue<DateTimeOffset>(4));
    }

    private static async Task EnsureRequestAsync(NpgsqlConnection conn, CreateLinkCommandMessage message, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand(
            """
            insert into link_requests (id, user_id, long_url, status, created_at, updated_at)
            values (@id, @userId, @longUrl, 'Pending', @now, @now)
            on conflict (id) do nothing
            """, conn);
        cmd.Parameters.AddWithValue("id", message.RequestId);
        cmd.Parameters.AddWithValue("userId", message.UserId);
        cmd.Parameters.AddWithValue("longUrl", message.LongUrl.Trim());
        cmd.Parameters.AddWithValue("now", message.RequestedAt);
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    private async Task<string?> CreateLinkAsync(NpgsqlConnection conn, CreateLinkCommandMessage message, CancellationToken ct)
    {
        const string alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddDays(Math.Max(1, workerOptions.Value.LinkTtlDays));

        for (var attempt = 0; attempt < 8; attempt++)
        {
            // Idempotência: se o request já ganhou código (retry após commit parcial), não cria outro link.
            var existing = await GetRequestStateAsync(conn, message.RequestId, ct).ConfigureAwait(false);
            if (existing?.Status == "Completed" && existing.Code is not null)
            {
                return existing.Code;
            }

            var code = GenerateCode(alphabet);
            await using var tx = await conn.BeginTransactionAsync(ct).ConfigureAwait(false);
            try
            {
                await using (var insert = new NpgsqlCommand(
                    """
                    insert into links (code, long_url, user_id, created_at, expires_at, is_active)
                    values (@code, @url, @userId, @now, @expires, true);
                    insert into link_stats (link_code, total_clicks, updated_at)
                    values (@code, 0, @now);
                    update link_requests
                    set status='Completed', code=@code, error_message=null, updated_at=now()
                    where id=@id and status <> 'Completed';
                    """, conn, tx))
                {
                    insert.Parameters.AddWithValue("code", code);
                    insert.Parameters.AddWithValue("url", message.LongUrl.Trim());
                    insert.Parameters.AddWithValue("userId", message.UserId);
                    insert.Parameters.AddWithValue("now", now);
                    insert.Parameters.AddWithValue("expires", expiresAt);
                    insert.Parameters.AddWithValue("id", message.RequestId);
                    await insert.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
                }

                await tx.CommitAsync(ct).ConfigureAwait(false);
                return code;
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                await tx.RollbackAsync(ct).ConfigureAwait(false);
                // Se colidiu por request_id/código já concluído, re-lê estado.
                var state = await GetRequestStateAsync(conn, message.RequestId, ct).ConfigureAwait(false);
                if (state?.Status == "Completed" && state.Code is not null)
                {
                    return state.Code;
                }
                logger.LogInformation("Colisão ao criar link. tentativa={Attempt}", attempt + 1);
            }
        }

        return null;
    }

    private static string GenerateCode(string alphabet)
    {
        Span<char> buffer = stackalloc char[7];
        for (var i = 0; i < buffer.Length; i++)
        {
            buffer[i] = alphabet[System.Security.Cryptography.RandomNumberGenerator.GetInt32(alphabet.Length)];
        }
        return new string(buffer);
    }

    private static async Task MarkFailedAsync(NpgsqlConnection conn, Guid requestId, string error, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand("update link_requests set status='Failed', error_message=@err, updated_at=now() where id=@id and status <> 'Completed'", conn);
        cmd.Parameters.AddWithValue("id", requestId);
        cmd.Parameters.AddWithValue("err", error);
        await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
    }

    private string BuildShortUrl(string code) => $"{workerOptions.Value.PublicBaseUrl.TrimEnd('/')}/{code}";

    private static Task PublishCreatedAsync(IChannel channel, RabbitMqSettings settings, LinkCreatedResultMessage message, CancellationToken ct)
        => PublishAsync(channel, settings.ResultExchange, settings.ResultCreatedRoutingKey, "salto.link.created.v1", message, ct);

    private static Task PublishFailedAsync(IChannel channel, RabbitMqSettings settings, LinkCreationFailedResultMessage message, CancellationToken ct)
        => PublishAsync(channel, settings.ResultExchange, settings.ResultFailedRoutingKey, "salto.link.failed.v1", message, ct);

    private static async Task PublishAsync<T>(IChannel channel, string exchange, string routingKey, string type, T message, CancellationToken ct)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(message, JsonOptions);
        var props = new BasicProperties { Persistent = true, ContentType = "application/json", Type = type, Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds()) };
        await channel.BasicPublishAsync(exchange: exchange, routingKey: routingKey, mandatory: false, basicProperties: props, body: body, cancellationToken: ct).ConfigureAwait(false);
    }

    private static async Task EnsureTopologyAsync(IChannel channel, RabbitMqSettings settings, CancellationToken ct)
    {
        await channel.ExchangeDeclareAsync(settings.CreateDeadLetterExchange, ExchangeType.Fanout, durable: true, autoDelete: false, arguments: null, cancellationToken: ct).ConfigureAwait(false);
        await channel.QueueDeclareAsync(settings.CreateDeadLetterQueue, durable: true, exclusive: false, autoDelete: false, arguments: null, cancellationToken: ct).ConfigureAwait(false);
        await channel.QueueBindAsync(settings.CreateDeadLetterQueue, settings.CreateDeadLetterExchange, string.Empty, cancellationToken: ct).ConfigureAwait(false);

        await channel.ExchangeDeclareAsync(settings.CreateExchange, ExchangeType.Direct, durable: true, autoDelete: false, arguments: null, cancellationToken: ct).ConfigureAwait(false);
        await channel.QueueDeclareAsync(settings.CreateQueue, durable: true, exclusive: false, autoDelete: false, arguments: new Dictionary<string, object?> { ["x-dead-letter-exchange"] = settings.CreateDeadLetterExchange }, cancellationToken: ct).ConfigureAwait(false);
        await channel.QueueBindAsync(settings.CreateQueue, settings.CreateExchange, settings.CreateQueue, cancellationToken: ct).ConfigureAwait(false);

        await channel.ExchangeDeclareAsync(settings.ResultExchange, ExchangeType.Direct, durable: true, autoDelete: false, arguments: null, cancellationToken: ct).ConfigureAwait(false);
    }

    private sealed record CreateLinkCommandMessage(Guid RequestId, Guid UserId, string LongUrl, DateTimeOffset RequestedAt);
    private sealed record LinkCreatedResultMessage(Guid RequestId, Guid UserId, string Code, string LongUrl, string ShortUrl, DateTimeOffset CreatedAt);
    private sealed record LinkCreationFailedResultMessage(Guid RequestId, Guid UserId, string LongUrl, string Reason, DateTimeOffset FailedAt);
    private sealed record RequestState(string Status, string? Code, string LongUrl, string? Error, DateTimeOffset UpdatedAt);
}
