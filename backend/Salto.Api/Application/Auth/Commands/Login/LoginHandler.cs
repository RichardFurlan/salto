using Salto.Api.Application.Abstractions.Auth;
using Salto.Api.Application.Auth.Commands.Register;
using Salto.Api.Domain.Users;

namespace Salto.Api.Application.Auth.Commands.Login;

public sealed record LoginCommand(string? Username, string? Password);

public sealed class LoginHandler(IUserRepository users, IPasswordHasherPort hasher, ITokenService tokens)
{
    public async Task<AuthResult> HandleAsync(LoginCommand command, CancellationToken cancellationToken = default)
    {
        var normalized = User.Normalize(command.Username);
        if (normalized is null || string.IsNullOrEmpty(command.Password))
        {
            return new AuthResult(false, null, null, "Usuário ou senha inválidos.");
        }

        var user = await users.FindByUsernameAsync(normalized, cancellationToken).ConfigureAwait(false);
        if (user is null || !hasher.Verify(command.Password, user.PasswordHash))
        {
            return new AuthResult(false, null, null, "Usuário ou senha inválidos.");
        }

        var token = tokens.CreateToken(user);
        return new AuthResult(true, token, new AuthUser(user.Id, user.Username), null);
    }
}
