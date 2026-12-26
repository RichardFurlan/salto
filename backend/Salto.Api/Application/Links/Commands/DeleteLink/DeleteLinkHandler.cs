using Salto.Api.Application.Abstractions.Cache;
using Salto.Api.Application.Abstractions.Persistence;

namespace Salto.Api.Application.Links.Commands.DeleteLink;

public sealed record DeleteLinkCommand(string Code, Guid UserId);

public sealed record DeleteLinkResult(bool Deleted)
{
    public static DeleteLinkResult Ok() => new(true);
    public static DeleteLinkResult Missing() => new(false);
}

public sealed class DeleteLinkHandler(ILinkRepository repository, ILinkCache cache)
{
    public async Task<DeleteLinkResult> HandleAsync(DeleteLinkCommand command, CancellationToken cancellationToken = default)
    {
        var link = await repository
            .FindForUserAsync(command.Code, command.UserId, cancellationToken)
            .ConfigureAwait(false);

        if (link is null)
        {
            return DeleteLinkResult.Missing();
        }

        await repository.RemoveAsync(link, cancellationToken).ConfigureAwait(false);
        await cache.RemoveAsync(command.Code, cancellationToken).ConfigureAwait(false);
        return DeleteLinkResult.Ok();
    }
}
