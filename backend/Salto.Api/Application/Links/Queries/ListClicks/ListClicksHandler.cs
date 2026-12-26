using Salto.Api.Application.Abstractions.Persistence;
using Salto.Api.Application.Links.Common;

namespace Salto.Api.Application.Links.Queries.ListClicks;

public sealed record ListClicksQuery(string Code, Guid UserId, DateTimeOffset? Before, int? Limit);

public sealed class ListClicksHandler(ILinkRepository repository)
{
    private const int DefaultPageSize = 50;
    private const int MaxPageSize = 200;

    public async Task<ClickListResponse?> HandleAsync(ListClicksQuery query, CancellationToken cancellationToken = default)
    {
        var exists = await repository
            .ExistsForUserAsync(query.Code, query.UserId, cancellationToken)
            .ConfigureAwait(false);

        if (!exists)
        {
            return null;
        }

        var pageSize = Math.Clamp(query.Limit ?? DefaultPageSize, 1, MaxPageSize);
        var clicks = await repository
            .ListClicksAsync(query.Code, query.Before, pageSize + 1, cancellationToken)
            .ConfigureAwait(false);

        DateTimeOffset? nextBefore = null;
        if (clicks.Count > pageSize)
        {
            clicks = clicks.Take(pageSize).ToList();
            nextBefore = clicks[^1].ClickedAt;
        }

        var items = clicks
            .Select(click => new ClickResponse(
                click.ClickId,
                click.ClickedAt,
                click.Referrer,
                click.UserAgent,
                click.Country))
            .ToList();

        return new ClickListResponse(items, nextBefore);
    }
}
