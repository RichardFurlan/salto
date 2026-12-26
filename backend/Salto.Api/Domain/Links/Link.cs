namespace Salto.Api.Domain.Links;

public sealed class Link
{
    // Construtor privado para o EF Core.
    private Link()
    {
    }

    private Link(string code, string longUrl, Guid userId, DateTimeOffset createdAt, DateTimeOffset expiresAt)
    {
        Code = code;
        LongUrl = longUrl;
        UserId = userId;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
        IsActive = true;
        Stats = new LinkStats(code, createdAt);
    }

    public string Code { get; private set; } = string.Empty;

    public string LongUrl { get; private set; } = string.Empty;

    public Guid UserId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public bool IsActive { get; private set; }

    public LinkStats Stats { get; private set; } = null!;

    public static Link Create(string code, DestinationUrl longUrl, Guid userId, DateTimeOffset createdAt, DateTimeOffset expiresAt)
    {
        if (!LinkCode.IsValid(code))
        {
            throw new ArgumentException("O código informado não é um código base62 de 7 caracteres.", nameof(code));
        }

        if (expiresAt <= createdAt)
        {
            throw new ArgumentOutOfRangeException(nameof(expiresAt), "A expiração deve ser posterior à criação.");
        }

        return new Link(code, longUrl.Value, userId, createdAt, expiresAt);
    }

    public LinkStatus StatusAt(DateTimeOffset now)
    {
        if (!IsActive)
        {
            return LinkStatus.Inactive;
        }

        return ExpiresAt <= now ? LinkStatus.Expired : LinkStatus.Active;
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;
}
