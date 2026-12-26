namespace Salto.Api.Infrastructure.Messaging;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public bool Enabled { get; init; }
    public string HostName { get; init; } = "localhost";
    public int Port { get; init; } = 5672;
    public string UserName { get; init; } = "guest";
    public string Password { get; init; } = "guest";
    public string VirtualHost { get; init; } = "/";

    // Clicks
    public string Exchange { get; init; } = "clicks";
    public string Queue { get; init; } = "clicks.write";
    public string DeadLetterExchange { get; init; } = "clicks.dlx";
    public string DeadLetterQueue { get; init; } = "clicks.dead";

    // Link creation (async command)
    public string CreateExchange { get; init; } = "links.create";
    public string CreateQueue { get; init; } = "links.create";
    public string CreateDeadLetterExchange { get; init; } = "links.create.dlx";
    public string CreateDeadLetterQueue { get; init; } = "links.create.dlq";

    // Results (consumer -> API/SignalR)
    public string ResultExchange { get; init; } = "links.result";
    public string ResultCreatedRoutingKey { get; init; } = "links.result.created";
    public string ResultFailedRoutingKey { get; init; } = "links.result.failed";
    public string ResultStatsRoutingKey { get; init; } = "links.result.stats";
    public string ResultQueue { get; init; } = "links.result.api";
}
