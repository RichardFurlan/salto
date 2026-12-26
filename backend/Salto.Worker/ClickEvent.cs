namespace Salto.Worker;

public sealed record ClickEvent(
    Guid ClickId,
    string LinkCode,
    DateTimeOffset ClickedAt,
    string? Referrer,
    string? UserAgent,
    string? Country);
