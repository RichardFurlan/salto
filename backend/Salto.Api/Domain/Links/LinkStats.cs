namespace Salto.Api.Domain.Links;

public sealed class LinkStats
{
    // Construtor privado para o EF Core.
    private LinkStats()
    {
    }

    internal LinkStats(string linkCode, DateTimeOffset now)
    {
        LinkCode = linkCode;
        TotalClicks = 0;
        UpdatedAt = now;
    }

    public string LinkCode { get; private set; } = string.Empty;

    public long TotalClicks { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public Link? Link { get; private set; }

    public void AddClicks(long count, DateTimeOffset now)
    {
        if (count <= 0)
        {
            return;
        }

        TotalClicks += count;
        UpdatedAt = now;
    }
}
