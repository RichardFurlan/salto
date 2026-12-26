namespace Salto.Api.Application.Abstractions.Messaging;

public sealed record ClickEvent(
    Guid ClickId,
    string LinkCode,
    DateTimeOffset ClickedAt,
    string? Referrer,
    string? UserAgent,
    string? Country);

/// <summary>
/// Porta de publicação de eventos de clique. A aplicação não conhece RabbitMQ.
/// </summary>
public interface IClickEventPublisher
{
    bool Enabled { get; }

    Task<bool> PublishAsync(ClickEvent clickEvent, CancellationToken cancellationToken = default);
}
