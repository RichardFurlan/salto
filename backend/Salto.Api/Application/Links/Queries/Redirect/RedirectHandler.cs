using Microsoft.Extensions.Logging;
using Salto.Api.Application.Abstractions.Cache;
using Salto.Api.Application.Abstractions.Messaging;
using Salto.Api.Application.Abstractions.Persistence;
using Salto.Api.Domain.Links;

namespace Salto.Api.Application.Links.Queries.Redirect;

public sealed record RedirectQuery(
    string Code,
    string? Referrer = null,
    string? UserAgent = null,
    string? Country = null);

public enum RedirectOutcome
{
    Found,
    NotFound,
    Gone
}

public sealed record RedirectResult(RedirectOutcome Outcome, string? Destination)
{
    public static RedirectResult Found(string destination) => new(RedirectOutcome.Found, destination);

    public static RedirectResult NotFound() => new(RedirectOutcome.NotFound, null);

    public static RedirectResult Gone() => new(RedirectOutcome.Gone, null);
}

/// <summary>
/// Caso de uso do caminho crítico: cache-aside, fallback para PostgreSQL e publicação do clique.
/// </summary>
public sealed class RedirectHandler(
    ILinkRepository repository,
    ILinkCache cache,
    IClickEventPublisher publisher,
    TimeProvider timeProvider,
    ILogger<RedirectHandler> logger)
{
    public async Task<RedirectResult> HandleAsync(RedirectQuery query, CancellationToken cancellationToken = default)
    {
        if (!LinkCode.IsValid(query.Code))
        {
            return RedirectResult.NotFound();
        }

        var now = timeProvider.GetUtcNow();
        var cached = await cache.GetAsync(query.Code, cancellationToken).ConfigureAwait(false);
        if (cached is not null)
        {
            return Resolve(query, cached, now);
        }

        var link = await repository.FindAsync(query.Code, cancellationToken).ConfigureAwait(false);
        if (link is null)
        {
            await cache.SetAsync(
                query.Code,
                new CachedLink(CachedLinkStatus.NotFound, null),
                expiresAtTtl: null,
                cancellationToken).ConfigureAwait(false);

            return RedirectResult.NotFound();
        }

        var status = link.StatusAt(now);
        var cachedStatus = status switch
        {
            LinkStatus.Active => CachedLinkStatus.Active,
            LinkStatus.Inactive => CachedLinkStatus.Inactive,
            LinkStatus.Expired => CachedLinkStatus.Expired,
            _ => CachedLinkStatus.NotFound
        };

        await cache.SetAsync(
            query.Code,
            new CachedLink(cachedStatus, status == LinkStatus.Active ? link.LongUrl : null),
            link.ExpiresAt - now,
            cancellationToken).ConfigureAwait(false);

        if (status != LinkStatus.Active)
        {
            return RedirectResult.Gone();
        }

        PublishClick(query, now);
        return RedirectResult.Found(link.LongUrl);
    }

    private RedirectResult Resolve(RedirectQuery query, CachedLink cached, DateTimeOffset now)
    {
        switch (cached.Status)
        {
            case CachedLinkStatus.NotFound:
                return RedirectResult.NotFound();

            case CachedLinkStatus.Inactive:
            case CachedLinkStatus.Expired:
                return RedirectResult.Gone();

            case CachedLinkStatus.Active when !string.IsNullOrWhiteSpace(cached.LongUrl):
                PublishClick(query, now);
                return RedirectResult.Found(cached.LongUrl!);

            default:
                logger.LogWarning("Cache com estado inesperado para o código {Code}.", query.Code);
                return RedirectResult.NotFound();
        }
    }

    private void PublishClick(RedirectQuery query, DateTimeOffset now)
    {
        var click = new ClickEvent(
            Guid.NewGuid(),
            query.Code,
            now,
            NullIfEmpty(query.Referrer),
            NullIfEmpty(query.UserAgent),
            NullIfEmpty(query.Country));

        // Analytics não pode atrasar o redirect. O publisher trata indisponibilidade do RabbitMQ.
        _ = publisher.PublishAsync(click, CancellationToken.None);
    }

    private static string? NullIfEmpty(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;
}
