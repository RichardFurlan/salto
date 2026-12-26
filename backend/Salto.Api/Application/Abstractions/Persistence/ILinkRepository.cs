using Salto.Api.Domain.Links;

namespace Salto.Api.Application.Abstractions.Persistence;

public interface ILinkRepository
{
    Task<bool> TryAddAsync(Link link, CancellationToken cancellationToken = default);
    Task<Link?> FindAsync(string code, CancellationToken cancellationToken = default);
    Task<Link?> FindForUserAsync(string code, Guid userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Link>> ListByUserAsync(Guid userId, int limit, CancellationToken cancellationToken = default);
    Task<bool> ExistsForUserAsync(string code, Guid userId, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
    Task RemoveAsync(Link link, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Click>> ListClicksAsync(string code, DateTimeOffset? before, int take, CancellationToken cancellationToken = default);
}

public interface ILinkRequestRepository
{
    Task AddAsync(LinkRequest request, CancellationToken cancellationToken = default);
    Task<LinkRequest?> FindAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LinkRequest>> ListByUserAsync(Guid userId, int limit, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
