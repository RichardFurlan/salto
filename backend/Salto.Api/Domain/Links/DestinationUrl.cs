namespace Salto.Api.Domain.Links;

/// <summary>
/// URL de destino já validada e normalizada. Só aceita http/https, sem credenciais embutidas.
/// </summary>
public sealed record DestinationUrl
{
    public const int MaxLength = 2048;

    private DestinationUrl(string value) => Value = value;

    public string Value { get; }

    public static bool TryCreate(string? raw, out DestinationUrl? destination, out string error)
    {
        destination = null;
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(raw))
        {
            error = "Informe uma URL.";
            return false;
        }

        var candidate = raw.Trim();
        if (candidate.Length > MaxLength)
        {
            error = $"A URL deve ter no máximo {MaxLength} caracteres.";
            return false;
        }

        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri))
        {
            error = "A URL informada não é válida.";
            return false;
        }

        if (uri.Scheme is not ("http" or "https"))
        {
            error = "Apenas URLs http e https são aceitas.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(uri.Host))
        {
            error = "A URL precisa ter um host válido.";
            return false;
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            error = "A URL não pode conter usuário ou senha.";
            return false;
        }

        destination = new DestinationUrl(uri.AbsoluteUri);
        return true;
    }

    public bool HasSameOriginAs(string baseUrl)
    {
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri))
        {
            return false;
        }

        var target = new Uri(Value);
        return string.Equals(target.Host, baseUri.Host, StringComparison.OrdinalIgnoreCase)
            && target.Port == baseUri.Port;
    }
}
