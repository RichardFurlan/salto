namespace Salto.Worker;

public sealed class RabbitMqSettings
{
    public bool Enabled { get; init; } = true;
    public string HostName { get; init; } = "localhost";
    public int Port { get; init; } = 5672;
    public string UserName { get; init; } = "guest";
    public string Password { get; init; } = "guest";
    public string VirtualHost { get; init; } = "/";

    public string Exchange { get; init; } = "clicks";
    public string Queue { get; init; } = "clicks.write";
    public string DeadLetterExchange { get; init; } = "clicks.dlx";
    public string DeadLetterQueue { get; init; } = "clicks.dead";
    public int Prefetch { get; init; } = 200;
    public int BatchSize { get; init; } = 200;

    public string CreateExchange { get; init; } = "links.create";
    public string CreateQueue { get; init; } = "links.create";
    public string CreateDeadLetterExchange { get; init; } = "links.create.dlx";
    public string CreateDeadLetterQueue { get; init; } = "links.create.dlq";

    public string ResultExchange { get; init; } = "links.result";
    public string ResultCreatedRoutingKey { get; init; } = "links.result.created";
    public string ResultFailedRoutingKey { get; init; } = "links.result.failed";
    public string ResultStatsRoutingKey { get; init; } = "links.result.stats";
}

public sealed class WorkerOptions
{
    public string PublicBaseUrl { get; init; } = "http://localhost:8080";
    public int LinkTtlDays { get; init; } = 365;
}
