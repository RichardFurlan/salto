using Salto.Api.Application.Abstractions.Auth;
using Salto.Api.Domain.Users;

namespace Salto.Api.Application.Auth.Commands.Register;

public sealed record RegisterCommand(string? Username, string? Password);
public sealed record AuthResult(bool Success, string? Token, AuthUser? User, string? Error);

public sealed class RegisterHandler(IUserRepository users, IPasswordHasherPort hasher, ITokenService tokens)
{
    public async Task<AuthResult> HandleAsync(RegisterCommand command, CancellationToken cancellationToken = default)
    {
        var (ok, passwordError) = ValidatePassword(command.Password);
        if (!ok)
        {
            return new AuthResult(false, null, null, passwordError);
        }

        var tempHash = hasher.Hash(command.Password!);
        var (user, error) = User.Create(Guid.NewGuid(), command.Username, tempHash, DateTimeOffset.UtcNow);
        if (user is null)
        {
            return new AuthResult(false, null, null, error);
        }

        var existing = await users.FindByUsernameAsync(user.Username, cancellationToken).ConfigureAwait(false);
        if (existing is not null)
        {
            return new AuthResult(false, null, null, "Esse nome de usuário já está em uso.");
        }

        var added = await users.AddAsync(user, cancellationToken).ConfigureAwait(false);
        if (!added)
        {
            return new AuthResult(false, null, null, "Esse nome de usuário já está em uso.");
        }

        var token = tokens.CreateToken(user);
        return new AuthResult(true, token, new AuthUser(user.Id, user.Username), null);
    }

    public static (bool Ok, string? Error) ValidatePassword(string? password)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            return (false, "Informe uma senha.");
        }

        if (password.Length < 6)
        {
            return (false, "A senha deve ter no mínimo 6 caracteres.");
        }

        var hasLetter = password.Any(char.IsLetter);
        var hasDigit = password.Any(char.IsDigit);
        if (!hasLetter || !hasDigit)
        {
            return (false, "A senha deve conter letras e números.");
        }

        return (true, null);
    }
}
