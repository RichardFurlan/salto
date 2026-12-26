namespace Salto.Api.Application.Abstractions.Messaging;

public sealed record CreateLinkCommandMessage(Guid RequestId, Guid UserId, string LongUrl, DateTimeOffset RequestedAt);

public sealed record LinkCreatedResultMessage(Guid RequestId, Guid UserId, string Code, string LongUrl, string ShortUrl, DateTimeOffset CreatedAt);
public sealed record LinkCreationFailedResultMessage(Guid RequestId, Guid UserId, string LongUrl, string Reason, DateTimeOffset FailedAt);
public sealed record LinkStatsUpdatedMessage(Guid UserId, string Code, long TotalClicks, DateTimeOffset UpdatedAt);

public interface ILinkCreationPublisher
{
    bool Enabled { get; }
    Task<bool> PublishAsync(CreateLinkCommandMessage message, CancellationToken cancellationToken = default);
}

public interface ILinkResultPublisher
{
    bool Enabled { get; }
    Task<bool> PublishCreatedAsync(LinkCreatedResultMessage message, CancellationToken cancellationToken = default);
    Task<bool> PublishFailedAsync(LinkCreationFailedResultMessage message, CancellationToken cancellationToken = default);
    Task<bool> PublishStatsUpdatedAsync(LinkStatsUpdatedMessage message, CancellationToken cancellationToken = default);
}
