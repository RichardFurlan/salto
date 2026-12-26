namespace Salto.Api.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Issuer { get; init; } = "salto";
    public string Audience { get; init; } = "salto-web";
    public string Key { get; init; } = "dev-only-change-me-to-a-long-random-secret-key-32+";
    public int ExpirationMinutes { get; init; } = 120;
}
