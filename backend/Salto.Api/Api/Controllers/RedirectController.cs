using Microsoft.AspNetCore.Mvc;
using Salto.Api.Application.Links.Queries.Redirect;

namespace Salto.Api.Api.Controllers;

/// <summary>
/// Caminho crítico: resolve o código curto, consulta cache/banco e publica o clique.
/// </summary>
[ApiController]
[Tags("Redirect")]
public sealed class RedirectController(RedirectHandler redirectHandler) : ControllerBase
{
    /// <summary>Redireciona o código curto para a URL original (302).</summary>
    /// <response code="302">Redirect com cache-aside e evento de clique publicado.</response>
    /// <response code="404">Código inexistente.</response>
    /// <response code="410">Link inativo ou expirado.</response>
    [HttpGet("/{code}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(StatusCodes.Status302Found)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status410Gone)]
    public async Task<IActionResult> Redirect(string code, CancellationToken cancellationToken)
    {
        var query = new RedirectQuery(
            code,
            NullIfEmpty(Request.Headers.Referer.ToString()),
            NullIfEmpty(Request.Headers.UserAgent.ToString()),
            NullIfEmpty(Request.Headers["CF-IPCountry"].ToString()));

        var result = await redirectHandler.HandleAsync(query, cancellationToken).ConfigureAwait(false);

        return result.Outcome switch
        {
            RedirectOutcome.Found => Redirect(result.Destination!),
            RedirectOutcome.Gone => new ContentResult
            {
                Content = "Link expirado ou inativo.",
                ContentType = "text/plain; charset=utf-8",
                StatusCode = StatusCodes.Status410Gone
            },
            _ => NotFound()
        };
    }

    private static string? NullIfEmpty(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;
}
