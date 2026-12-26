using Salto.Api.Application.Abstractions.Auth;

namespace Salto.Api.Application.Auth.Queries.Me;

public sealed record MeQuery(Guid UserId);

public sealed class MeHandler(IUserRepository users)
{
    public async Task<AuthUser?> HandleAsync(MeQuery query, CancellationToken cancellationToken = default)
    {
        var user = await users.FindByIdAsync(query.UserId, cancellationToken).ConfigureAwait(false);
        return user is null ? null : new AuthUser(user.Id, user.Username);
    }
}
