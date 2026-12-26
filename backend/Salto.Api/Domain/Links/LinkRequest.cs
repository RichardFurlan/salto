namespace Salto.Api.Domain.Links;

public sealed class LinkRequest
{
    private LinkRequest() { }

    private LinkRequest(Guid id, Guid userId, string longUrl, LinkRequestStatus status, DateTimeOffset createdAt)
    {
        Id = id;
        UserId = userId;
        LongUrl = longUrl;
        Status = status;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string LongUrl { get; private set; } = string.Empty;
    public LinkRequestStatus Status { get; private set; }
    public string? Code { get; private set; }
    public string? ErrorMessage { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static LinkRequest Pending(Guid id, Guid userId, string longUrl, DateTimeOffset now) =>
        new(id, userId, longUrl.Trim(), LinkRequestStatus.Pending, now);

    public void MarkCompleted(string code, DateTimeOffset now)
    {
        Status = LinkRequestStatus.Completed;
        Code = code;
        ErrorMessage = null;
        UpdatedAt = now;
    }

    public void MarkFailed(string message, DateTimeOffset now)
    {
        Status = LinkRequestStatus.Failed;
        ErrorMessage = message;
        UpdatedAt = now;
    }
}

public enum LinkRequestStatus
{
    Pending = 0,
    Completed = 1,
    Failed = 2
}
