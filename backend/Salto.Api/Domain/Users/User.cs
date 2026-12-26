namespace Salto.Api.Domain.Users;

public sealed class User
{
    private User() { }

    private User(Guid id, string username, string passwordHash, DateTimeOffset createdAt)
    {
        Id = id;
        Username = username;
        PasswordHash = passwordHash;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public string Username { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }

    public static (User? User, string? Error) Create(Guid id, string? username, string passwordHash, DateTimeOffset createdAt)
    {
        var normalized = Normalize(username);
        if (normalized is null)
        {
            return (null, "Informe um nome de usuário.");
        }

        if (normalized.Length is < 3 or > 32)
        {
            return (null, "O usuário deve ter entre 3 e 32 caracteres.");
        }

        foreach (var c in normalized)
        {
            if (!char.IsLetterOrDigit(c) && c is not ('_' or '.' or '-'))
            {
                return (null, "O usuário pode conter apenas letras, números, ponto, hífen ou underscore.");
            }
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            return (null, "Hash de senha inválido.");
        }

        return (new User(id, normalized, passwordHash, createdAt), null);
    }

    public static string? Normalize(string? username) =>
        string.IsNullOrWhiteSpace(username) ? null : username.Trim().ToLowerInvariant();
}
