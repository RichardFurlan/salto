using Microsoft.Extensions.Options;
using Salto.Api.Application.Abstractions.Cache;
using Salto.Api.Application.Abstractions.Persistence;
using Salto.Api.Application.Links.Common;
using Salto.Api.Application.Options;

namespace Salto.Api.Application.Links.Commands.UpdateLink;

public sealed record UpdateLinkCommand(string Code, Guid UserId, bool IsActive);

public sealed record UpdateLinkResult(LinkResponse? Link, bool NotFound)
{
    public static UpdateLinkResult Ok(LinkResponse link) => new(link, false);
    public static UpdateLinkResult Missing() => new(null, true);
}

public sealed class UpdateLinkHandler(
    ILinkRepository repository,
    ILinkCache cache,
    IOptions<SaltoOptions> options,
    TimeProvider timeProvider)
{
    public async Task<UpdateLinkResult> HandleAsync(UpdateLinkCommand command, CancellationToken cancellationToken = default)
    {
        var link = await repository
            .FindForUserAsync(command.Code, command.UserId, cancellationToken)
            .ConfigureAwait(false);

        if (link is null)
        {
            return UpdateLinkResult.Missing();
        }

        if (command.IsActive) link.Activate();
        else link.Deactivate();

        await repository.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await cache.RemoveAsync(command.Code, cancellationToken).ConfigureAwait(false);

        var now = timeProvider.GetUtcNow();
        var totalClicks = link.Stats?.TotalClicks ?? 0;
        return UpdateLinkResult.Ok(LinkResponse.From(link, totalClicks, options.Value.PublicBaseUrl, now));
    }
}
