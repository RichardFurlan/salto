using Salto.Api.Domain.Users;

namespace Salto.Api.Application.Abstractions.Auth;

public interface IUserRepository
{
    Task<User?> FindByUsernameAsync(string normalizedUsername, CancellationToken cancellationToken = default);
    Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> AddAsync(User user, CancellationToken cancellationToken = default);
}

public interface IPasswordHasherPort
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}

public interface ITokenService
{
    string CreateToken(User user);
}

public sealed record AuthUser(Guid Id, string Username);
