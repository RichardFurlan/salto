using Salto.Api.Domain.Links;

namespace Salto.Api.Application.Links.Common;

public sealed record CreateLinkRequest(string? LongUrl);

public sealed record UpdateLinkRequest(bool? IsActive);

public sealed record LinkRequestAcceptedResponse(Guid RequestId, string Status, string LongUrl);

public sealed record LinkRequestStatusResponse(Guid RequestId, string Status, string? Code, string? ShortUrl, string LongUrl, string? Error);

public sealed record LinkResponse(
    string Code,
    string ShortUrl,
    string LongUrl,
    string Status,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    long TotalClicks)
{
    public static LinkResponse From(
        Link link,
        long totalClicks,
        string publicBaseUrl,
        DateTimeOffset now) =>
        new(
            link.Code,
            $"{publicBaseUrl.TrimEnd('/')}/{link.Code}",
            link.LongUrl,
            ToText(link.StatusAt(now)),
            link.IsActive,
            link.CreatedAt,
            link.ExpiresAt,
            totalClicks);

    private static string ToText(LinkStatus status) =>
        status switch
        {
            LinkStatus.Active => "active",
            LinkStatus.Inactive => "inactive",
            LinkStatus.Expired => "expired",
            _ => "unknown"
        };
}

public sealed record LinkListResponse(IReadOnlyList<LinkResponse> Items);

public sealed record ClickResponse(
    Guid ClickId,
    DateTimeOffset ClickedAt,
    string? Referrer,
    string? UserAgent,
    string? Country);

public sealed record ClickListResponse(IReadOnlyList<ClickResponse> Items, DateTimeOffset? NextBefore);
