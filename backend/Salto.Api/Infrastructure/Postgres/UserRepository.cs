using Microsoft.EntityFrameworkCore;
using Npgsql;
using Salto.Api.Application.Abstractions.Auth;
using Salto.Api.Domain.Users;

namespace Salto.Api.Infrastructure.Postgres;

public sealed class UserRepository(SaltoDbContext db) : IUserRepository
{
    public Task<User?> FindByUsernameAsync(string normalizedUsername, CancellationToken cancellationToken = default) =>
        db.Users.FirstOrDefaultAsync(x => x.Username == normalizedUsername, cancellationToken);

    public Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Users.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<bool> AddAsync(User user, CancellationToken cancellationToken = default)
    {
        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }
}
