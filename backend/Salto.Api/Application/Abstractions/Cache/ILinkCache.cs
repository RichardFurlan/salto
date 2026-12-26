namespace Salto.Api.Application.Abstractions.Cache;

public enum CachedLinkStatus
{
    NotFound,
    Active,
    Inactive,
    Expired
}

public sealed record CachedLink(CachedLinkStatus Status, string? LongUrl);

/// <summary>
/// Porta de cache de leitura dos redirects. A aplicação não conhece Redis.
/// </summary>
public interface ILinkCache
{
    bool Enabled { get; }

    Task<CachedLink?> GetAsync(string code, CancellationToken cancellationToken = default);

    Task SetAsync(
        string code,
        CachedLink value,
        TimeSpan? expiresAtTtl = null,
        CancellationToken cancellationToken = default);

    Task RemoveAsync(string code, CancellationToken cancellationToken = default);
}
