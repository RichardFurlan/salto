using Microsoft.Extensions.Options;
using Salto.Api.Application.Abstractions.Persistence;
using Salto.Api.Application.Links.Common;
using Salto.Api.Application.Options;

namespace Salto.Api.Application.Links.Queries.GetLink;

public sealed record GetLinkQuery(string Code, Guid UserId);

public sealed class GetLinkHandler(
    ILinkRepository repository,
    IOptions<SaltoOptions> options,
    TimeProvider timeProvider)
{
    public async Task<LinkResponse?> HandleAsync(GetLinkQuery query, CancellationToken cancellationToken = default)
    {
        var link = await repository
            .FindForUserAsync(query.Code, query.UserId, cancellationToken)
            .ConfigureAwait(false);

        return link is null
            ? null
            : LinkResponse.From(
                link,
                link.Stats?.TotalClicks ?? 0,
                options.Value.PublicBaseUrl,
                timeProvider.GetUtcNow());
    }
}
