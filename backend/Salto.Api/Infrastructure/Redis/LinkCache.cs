using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Salto.Api.Application.Abstractions.Cache;
using StackExchange.Redis;

namespace Salto.Api.Infrastructure.Redis;

public sealed class LinkCache(
    IRedisConnectionFactory connectionFactory,
    IOptions<RedisOptions> options,
    ILogger<LinkCache> logger) : ILinkCache
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    // README: TTL padrão 24h para positivos; cache negativo por pouco tempo (60s).
    private static readonly TimeSpan PositiveDefaultTtl = TimeSpan.FromHours(24);
    private static readonly TimeSpan NegativeTtl = TimeSpan.FromSeconds(60);

    public bool Enabled => options.Value.Enabled;

    public async Task<CachedLink?> GetAsync(string code, CancellationToken cancellationToken = default)
    {
        var db = await GetDbAsync(cancellationToken).ConfigureAwait(false);
        if (db is null)
        {
            return null;
        }

        try
        {
            var value = await db.StringGetAsync(Key(code)).ConfigureAwait(false);
            if (!value.HasValue)
            {
                return null;
            }

            return JsonSerializer.Deserialize<CachedLink>((string)value!, JsonOptions);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Falha ao ler cache do link {Code}.", code);
            return null;
        }
    }

    public async Task SetAsync(
        string code,
        CachedLink value,
        TimeSpan? expiresAtTtl = null,
        CancellationToken cancellationToken = default)
    {
        var db = await GetDbAsync(cancellationToken).ConfigureAwait(false);
        if (db is null)
        {
            return;
        }

        try
        {
            var ttl = ComputeTtl(value.Status, expiresAtTtl);
            if (ttl <= TimeSpan.Zero)
            {
                return;
            }

            var payload = JsonSerializer.Serialize(value, JsonOptions);
            await db.StringSetAsync(Key(code), payload, ttl).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Falha ao gravar cache do link {Code}.", code);
        }
    }

    public async Task RemoveAsync(string code, CancellationToken cancellationToken = default)
    {
        var db = await GetDbAsync(cancellationToken).ConfigureAwait(false);
        if (db is null)
        {
            return;
        }

        try
        {
            await db.KeyDeleteAsync(Key(code)).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Falha ao invalidar cache do link {Code}.", code);
        }
    }

    private async Task<IDatabase?> GetDbAsync(CancellationToken cancellationToken)
    {
        var connection = await connectionFactory.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        return connection?.GetDatabase();
    }

    private static TimeSpan ComputeTtl(CachedLinkStatus status, TimeSpan? expiresAtTtl)
    {
        TimeSpan baseTtl;
        if (status == CachedLinkStatus.Active)
        {
            baseTtl = expiresAtTtl.HasValue && expiresAtTtl.Value < PositiveDefaultTtl
                ? expiresAtTtl.Value
                : PositiveDefaultTtl;
        }
        else
        {
            baseTtl = NegativeTtl;
            if (expiresAtTtl.HasValue && expiresAtTtl.Value < baseTtl)
            {
                baseTtl = expiresAtTtl.Value;
            }
        }

        return ApplyJitter(baseTtl);
    }

    private static TimeSpan ApplyJitter(TimeSpan ttl)
    {
        // Jitter de +-10% para evitar expirações simultâneas (README seção 7).
        var seconds = ttl.TotalSeconds;
        if (seconds <= 1)
        {
            return ttl;
        }

        var delta = seconds * 0.10;
        var jittered = seconds + ((RandomNumberGenerator.GetInt32(-1000, 1001) / 1000.0) * delta);
        return TimeSpan.FromSeconds(Math.Max(1, jittered));
    }

    private static RedisKey Key(string code) => $"link:{code}";
}
