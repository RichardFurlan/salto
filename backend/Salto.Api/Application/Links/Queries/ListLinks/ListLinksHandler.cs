using Microsoft.Extensions.Options;
using Salto.Api.Application.Abstractions.Persistence;
using Salto.Api.Application.Links.Common;
using Salto.Api.Application.Options;

namespace Salto.Api.Application.Links.Queries.ListLinks;

public sealed record ListLinksQuery(Guid UserId, int Limit = 100);

public sealed class ListLinksHandler(
    ILinkRepository repository,
    IOptions<SaltoOptions> options,
    TimeProvider timeProvider)
{
    public async Task<LinkListResponse> HandleAsync(ListLinksQuery query, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var now = timeProvider.GetUtcNow();

        var links = await repository
            .ListByUserAsync(query.UserId, query.Limit, cancellationToken)
            .ConfigureAwait(false);

        var items = links
            .Select(link => LinkResponse.From(link, link.Stats?.TotalClicks ?? 0, settings.PublicBaseUrl, now))
            .ToList();

        return new LinkListResponse(items);
    }
}
