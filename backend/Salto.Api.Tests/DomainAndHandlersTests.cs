using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Salto.Api.Application.Abstractions.Cache;
using Salto.Api.Application.Abstractions.Messaging;
using Salto.Api.Application.Abstractions.Persistence;
using Salto.Api.Application.Links.Commands.RequestLink;
using Salto.Api.Application.Links.Queries.Redirect;
using Salto.Api.Application.Options;
using Salto.Api.Domain.Links;
using Xunit;

namespace Salto.Api.Tests;

public sealed class DomainTests
{
    [Theory]
    [InlineData("https://example.com/artigo")]
    [InlineData("http://example.com")]
    public void DestinationUrl_accepts_http_and_https(string value)
    {
        Assert.True(DestinationUrl.TryCreate(value, out var destination, out var error));
        Assert.NotNull(destination);
        Assert.Empty(error);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("data:text/html,hello")]
    [InlineData("ftp://example.com/file")]
    [InlineData("https://user:pass@example.com")]
    [InlineData("nao-e-url")]
    [InlineData("")]
    public void DestinationUrl_rejects_invalid_values(string value)
    {
        Assert.False(DestinationUrl.TryCreate(value, out var destination, out var error));
        Assert.Null(destination);
        Assert.NotEmpty(error);
    }

    [Fact]
    public void LinkCode_generates_seven_base62_characters()
    {
        for (var i = 0; i < 500; i++)
        {
            var code = LinkCode.New();
            Assert.Equal(7, code.Length);
            Assert.True(LinkCode.IsValid(code));
        }
    }

    [Fact]
    public void Link_exposes_status_and_only_changes_through_behaviour()
    {
        var now = new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
        var link = Link.Create(
            "Ab12xYz",
            DestinationUrl.TryCreate("https://example.com", out var destination, out _) ? destination! : throw new InvalidOperationException(),
            Guid.NewGuid(),
            now,
            now.AddYears(1));

        Assert.Equal(LinkStatus.Active, link.StatusAt(now));
        link.Deactivate();
        Assert.Equal(LinkStatus.Inactive, link.StatusAt(now));
        link.Activate();
        Assert.Equal(LinkStatus.Expired, link.StatusAt(now.AddYears(2)));
    }
}

public sealed class RequestLinkCreationHandlerTests
{
    [Fact]
    public async Task Valid_request_is_persisted_as_pending_and_published()
    {
        var requests = new InMemoryLinkRequestRepository();
        var publisher = new RecordingCreationPublisher { EnabledResult = true };
        var handler = new RequestLinkCreationHandler(requests, publisher, new FixedTimeProvider(DateTimeOffset.UtcNow), NullLogger<RequestLinkCreationHandler>.Instance);

        var result = await handler.HandleAsync(new RequestLinkCommand(Guid.NewGuid(), "https://example.com/v1"));

        Assert.True(result.Accepted);
        Assert.NotNull(result.RequestId);
        Assert.Equal("pending", result.Status);
        Assert.Single(requests.Items);
        Assert.Equal(LinkRequestStatus.Pending, requests.Items[0].Status);
        Assert.Single(publisher.Messages);
    }

    [Fact]
    public async Task Invalid_url_is_rejected_without_persisting()
    {
        var requests = new InMemoryLinkRequestRepository();
        var publisher = new RecordingCreationPublisher { EnabledResult = true };
        var handler = new RequestLinkCreationHandler(requests, publisher, new FixedTimeProvider(DateTimeOffset.UtcNow), NullLogger<RequestLinkCreationHandler>.Instance);

        var result = await handler.HandleAsync(new RequestLinkCommand(Guid.NewGuid(), ""));

        Assert.False(result.Accepted);
        Assert.Empty(requests.Items);
        Assert.Empty(publisher.Messages);
    }

    [Fact]
    public async Task Publish_failure_marks_request_failed()
    {
        var requests = new InMemoryLinkRequestRepository();
        var publisher = new RecordingCreationPublisher { EnabledResult = false };
        var handler = new RequestLinkCreationHandler(requests, publisher, new FixedTimeProvider(DateTimeOffset.UtcNow), NullLogger<RequestLinkCreationHandler>.Instance);

        var result = await handler.HandleAsync(new RequestLinkCommand(Guid.NewGuid(), "https://example.com/v1"));

        Assert.False(result.Accepted);
        Assert.Single(requests.Items);
        Assert.Equal(LinkRequestStatus.Failed, requests.Items[0].Status);
    }
}

public sealed class RedirectHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Miss_goes_to_database_and_warms_cache()
    {
        var repository = new InMemoryLinkRepository();
        var link = NewLink("Ab12xYz", "https://example.com");
        repository.Links.Add(link);

        var cache = new InMemoryLinkCache();
        var publisher = new RecordingPublisher();
        var handler = new RedirectHandler(repository, cache, publisher, new FixedTimeProvider(Now), NullLogger<RedirectHandler>.Instance);

        var result = await handler.HandleAsync(new RedirectQuery("Ab12xYz", Referrer: "https://ref.example"));

        Assert.Equal(RedirectOutcome.Found, result.Outcome);
        Assert.Equal("https://example.com/", result.Destination);
        Assert.True(cache.Values.ContainsKey("Ab12xYz"));
        Assert.Single(publisher.Events);
        Assert.Equal("https://ref.example", publisher.Events[0].Referrer);
    }

    [Fact]
    public async Task Cache_hit_does_not_query_database_again()
    {
        var repository = new InMemoryLinkRepository();
        repository.Links.Add(NewLink("Ab12xYz", "https://example.com"));
        var cache = new InMemoryLinkCache { Values = { ["Ab12xYz"] = new CachedLink(CachedLinkStatus.Active, "https://example.com/") } };
        var publisher = new RecordingPublisher();
        var handler = new RedirectHandler(repository, cache, publisher, new FixedTimeProvider(Now), NullLogger<RedirectHandler>.Instance);

        var result = await handler.HandleAsync(new RedirectQuery("Ab12xYz"));

        Assert.Equal(RedirectOutcome.Found, result.Outcome);
        Assert.Equal(0, repository.FindCalls);
    }

    [Fact]
    public async Task Unknown_code_returns_not_found_and_negative_caches()
    {
        var repository = new InMemoryLinkRepository();
        var cache = new InMemoryLinkCache();
        var publisher = new RecordingPublisher();
        var handler = new RedirectHandler(repository, cache, publisher, new FixedTimeProvider(Now), NullLogger<RedirectHandler>.Instance);

        var result = await handler.HandleAsync(new RedirectQuery("Ab12xYz"));

        Assert.Equal(RedirectOutcome.NotFound, result.Outcome);
        Assert.Equal(CachedLinkStatus.NotFound, cache.Values["Ab12xYz"].Status);
    }

    private static Link NewLink(string code, string url)
    {
        DestinationUrl.TryCreate(url, out var destination, out _);
        return Link.Create(code, destination!, Guid.Parse("00000000-0000-0000-0000-000000000001"), Now, Now.AddYears(1));
    }
}

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

internal sealed class InMemoryLinkCache : ILinkCache
{
    public Dictionary<string, CachedLink> Values { get; } = new(StringComparer.Ordinal);
    public bool Enabled => true;
    public Task<CachedLink?> GetAsync(string code, CancellationToken cancellationToken = default) => Task.FromResult(Values.TryGetValue(code, out var value) ? value : null);
    public Task SetAsync(string code, CachedLink value, TimeSpan? expiresAtTtl = null, CancellationToken cancellationToken = default) { Values[code] = value; return Task.CompletedTask; }
    public Task RemoveAsync(string code, CancellationToken cancellationToken = default) { Values.Remove(code); return Task.CompletedTask; }
}

internal sealed class InMemoryLinkRepository : ILinkRepository
{
    public List<Link> Links { get; } = [];
    public List<Click> Clicks { get; } = [];
    public int FindCalls { get; private set; }

    public Task<bool> TryAddAsync(Link link, CancellationToken cancellationToken = default)
    {
        if (Links.Any(item => item.Code == link.Code)) return Task.FromResult(false);
        Links.Add(link); return Task.FromResult(true);
    }
    public Task<Link?> FindAsync(string code, CancellationToken cancellationToken = default) { FindCalls++; return Task.FromResult(Links.FirstOrDefault(link => link.Code == code)); }
    public Task<Link?> FindForUserAsync(string code, Guid userId, CancellationToken cancellationToken = default) => Task.FromResult(Links.FirstOrDefault(link => link.Code == code && link.UserId == userId));
    public Task<IReadOnlyList<Link>> ListByUserAsync(Guid userId, int limit, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Link>>(Links.Where(link => link.UserId == userId).Take(limit).ToList());
    public Task<bool> ExistsForUserAsync(string code, Guid userId, CancellationToken cancellationToken = default) => Task.FromResult(Links.Any(link => link.Code == code && link.UserId == userId));
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task RemoveAsync(Link link, CancellationToken cancellationToken = default) { Links.Remove(link); return Task.CompletedTask; }
    public Task<IReadOnlyList<Click>> ListClicksAsync(string code, DateTimeOffset? before, int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Click>>(Clicks.Where(click => click.LinkCode == code).OrderByDescending(c => c.ClickedAt).Take(take).ToList());
}

internal sealed class InMemoryLinkRequestRepository : ILinkRequestRepository
{
    public List<LinkRequest> Items { get; } = [];
    public Task AddAsync(LinkRequest request, CancellationToken cancellationToken = default) { Items.Add(request); return Task.CompletedTask; }
    public Task<LinkRequest?> FindAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(Items.FirstOrDefault(x => x.Id == id));
    public Task<IReadOnlyList<LinkRequest>> ListByUserAsync(Guid userId, int limit, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<LinkRequest>>(Items.Where(x => x.UserId == userId).Take(limit).ToList());
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}

internal sealed class RecordingPublisher : IClickEventPublisher
{
    public List<ClickEvent> Events { get; } = [];
    public bool Enabled => true;
    public Task<bool> PublishAsync(ClickEvent clickEvent, CancellationToken cancellationToken = default) { Events.Add(clickEvent); return Task.FromResult(true); }
}

internal sealed class RecordingCreationPublisher : ILinkCreationPublisher
{
    public List<CreateLinkCommandMessage> Messages { get; } = [];
    public bool Enabled => true;
    public bool EnabledResult { get; set; } = true;
    public Task<bool> PublishAsync(CreateLinkCommandMessage message, CancellationToken cancellationToken = default)
    {
        Messages.Add(message);
        return Task.FromResult(EnabledResult);
    }
}
