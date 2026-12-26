namespace Salto.Api.Domain.Links;

public sealed class Click
{
    // Construtor privado para o EF Core.
    private Click()
    {
    }

    public Click(
        Guid clickId,
        string linkCode,
        DateTimeOffset clickedAt,
        string? referrer,
        string? userAgent,
        string? country)
    {
        if (clickId == Guid.Empty)
        {
            throw new ArgumentException("O identificador do clique é obrigatório.", nameof(clickId));
        }

        if (!Salto.Api.Domain.Links.LinkCode.IsValid(linkCode))
        {
            throw new ArgumentException("O código do link é inválido.", nameof(linkCode));
        }

        ClickId = clickId;
        LinkCode = linkCode;
        ClickedAt = clickedAt;
        Referrer = referrer;
        UserAgent = userAgent;
        Country = country;
    }

    public Guid ClickId { get; private set; }

    public string LinkCode { get; private set; } = string.Empty;

    public DateTimeOffset ClickedAt { get; private set; }

    public string? Referrer { get; private set; }

    public string? UserAgent { get; private set; }

    public string? Country { get; private set; }
}
