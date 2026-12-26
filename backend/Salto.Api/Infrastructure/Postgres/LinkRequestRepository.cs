using Microsoft.EntityFrameworkCore;
using Salto.Api.Application.Abstractions.Persistence;
using Salto.Api.Domain.Links;

namespace Salto.Api.Infrastructure.Postgres;

public sealed class LinkRequestRepository(SaltoDbContext db) : ILinkRequestRepository
{
    public async Task AddAsync(LinkRequest request, CancellationToken cancellationToken = default)
    {
        db.LinkRequests.Add(request);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public Task<LinkRequest?> FindAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.LinkRequests.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<LinkRequest>> ListByUserAsync(Guid userId, int limit, CancellationToken cancellationToken = default) =>
        await db.LinkRequests.AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .Take(limit)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => db.SaveChangesAsync(cancellationToken);
}
