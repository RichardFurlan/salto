using Microsoft.EntityFrameworkCore;
using Npgsql;
using Salto.Api.Application.Abstractions.Persistence;
using Salto.Api.Domain.Links;

namespace Salto.Api.Infrastructure.Postgres;

public sealed class LinkRepository(SaltoDbContext db) : ILinkRepository
{
    public async Task<bool> TryAddAsync(Link link, CancellationToken cancellationToken = default)
    {
        db.Links.Add(link);

        try
        {
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            // Colisao de codigo: descarta o estado e deixa o caso de uso tentar outro codigo.
            db.ChangeTracker.Clear();
            return false;
        }
    }

    public Task<Link?> FindAsync(string code, CancellationToken cancellationToken = default) =>
        db.Links
            .AsNoTracking()
            .FirstOrDefaultAsync(link => link.Code == code, cancellationToken);

    public Task<Link?> FindForUserAsync(string code, Guid userId, CancellationToken cancellationToken = default) =>
        db.Links
            .Include(link => link.Stats)
            .FirstOrDefaultAsync(link => link.Code == code && link.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<Link>> ListByUserAsync(Guid userId, int limit, CancellationToken cancellationToken = default) =>
        await db.Links
            .AsNoTracking()
            .Include(link => link.Stats)
            .Where(link => link.UserId == userId)
            .OrderByDescending(link => link.CreatedAt)
            .Take(limit)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

    public Task<bool> ExistsForUserAsync(string code, Guid userId, CancellationToken cancellationToken = default) =>
        db.Links
            .AsNoTracking()
            .AnyAsync(link => link.Code == code && link.UserId == userId, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);

    public async Task RemoveAsync(Link link, CancellationToken cancellationToken = default)
    {
        db.Links.Remove(link);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<Click>> ListClicksAsync(
        string code,
        DateTimeOffset? before,
        int take,
        CancellationToken cancellationToken = default)
    {
        var query = db.Clicks
            .AsNoTracking()
            .Where(click => click.LinkCode == code);

        if (before.HasValue)
        {
            query = query.Where(click => click.ClickedAt < before.Value);
        }

        return await query
            .OrderByDescending(click => click.ClickedAt)
            .Take(take)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    private static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
