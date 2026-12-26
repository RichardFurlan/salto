using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Salto.Api.Application.Abstractions.Persistence;
using Salto.Api.Application.Links.Commands.DeleteLink;
using Salto.Api.Application.Links.Commands.RequestLink;
using Salto.Api.Application.Links.Commands.UpdateLink;
using Salto.Api.Application.Links.Common;
using Salto.Api.Application.Links.Queries.GetLink;
using Salto.Api.Application.Links.Queries.ListClicks;
using Salto.Api.Application.Links.Queries.ListLinks;
using Salto.Api.Application.Options;

namespace Salto.Api.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/links")]
[Produces("application/json")]
[Tags("Links")]
public sealed class LinksController(
    RequestLinkCreationHandler requestLinkCreation,
    UpdateLinkHandler updateLink,
    DeleteLinkHandler deleteLink,
    ListLinksHandler listLinks,
    GetLinkHandler getLink,
    ListClicksHandler listClicks,
    ILinkRequestRepository linkRequests,
    IOptions<SaltoOptions> options) : ControllerBase
{
    /// <summary>Solicita a criação de um link curto. O processamento é assíncrono via RabbitMQ.</summary>
    /// <response code="202">Solicitação aceita e enfileirada.</response>
    /// <response code="400">Requisição inválida.</response>
    /// <response code="503">Não foi possível enfileirar a solicitação.</response>
    [HttpPost]
    [ProducesResponseType(typeof(LinkRequestAcceptedResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Create([FromBody] CreateLinkRequest request, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null) return Unauthorized();

        var result = await requestLinkCreation
            .HandleAsync(new RequestLinkCommand(userId.Value, request.LongUrl), cancellationToken)
            .ConfigureAwait(false);

        if (!result.Accepted || result.RequestId is null)
        {
            var status = result.Error?.Contains("enfileirar", StringComparison.OrdinalIgnoreCase) == true
                ? StatusCodes.Status503ServiceUnavailable
                : StatusCodes.Status400BadRequest;
            return Problem(title: "Não foi possível aceitar a solicitação.", detail: result.Error, statusCode: status);
        }

        return Accepted(new LinkRequestAcceptedResponse(result.RequestId.Value, "pending", request.LongUrl?.Trim() ?? string.Empty));
    }

    /// <summary>Consulta o status de uma solicitação de criação de link.</summary>
    [HttpGet("requests/{requestId:guid}")]
    [ProducesResponseType(typeof(LinkRequestStatusResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRequest(Guid requestId, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null) return Unauthorized();

        var request = await linkRequests.FindAsync(requestId, cancellationToken).ConfigureAwait(false);
        if (request is null || request.UserId != userId.Value) return NotFound();

        var shortUrl = request.Code is null ? null : $"{options.Value.PublicBaseUrl.TrimEnd('/')}/{request.Code}";
        return Ok(new LinkRequestStatusResponse(request.Id, request.Status.ToString().ToLowerInvariant(), request.Code, shortUrl, request.LongUrl, request.ErrorMessage));
    }

    /// <summary>Lista os links do usuário autenticado, mais recentes primeiro.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(LinkListResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<LinkListResponse>> List(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null) return Unauthorized();

        var result = await listLinks
            .HandleAsync(new ListLinksQuery(userId.Value), cancellationToken)
            .ConfigureAwait(false);

        return Ok(result);
    }

    /// <summary>Busca um link pelo código curto, incluindo o total de cliques.</summary>
    [HttpGet("{code}")]
    [ProducesResponseType(typeof(LinkResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByCode(string code, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null) return Unauthorized();
        var link = await getLink.HandleAsync(new GetLinkQuery(code, userId.Value), cancellationToken).ConfigureAwait(false);
        return link is null ? NotFound() : Ok(link);
    }

    /// <summary>Ativa ou desativa um link.</summary>
    [HttpPatch("{code}")]
    [ProducesResponseType(typeof(LinkResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(string code, [FromBody] UpdateLinkRequest request, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null) return Unauthorized();
        if (request.IsActive is null)
        {
            return Problem(title: "Requisição inválida.", detail: "Informe isActive como true ou false.", statusCode: StatusCodes.Status400BadRequest);
        }

        var result = await updateLink.HandleAsync(new UpdateLinkCommand(code, userId.Value, request.IsActive.Value), cancellationToken).ConfigureAwait(false);
        return result.NotFound ? NotFound() : Ok(result.Link);
    }

    /// <summary>Remove um link e invalida o cache do redirect.</summary>
    [HttpDelete("{code}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(string code, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null) return Unauthorized();
        var result = await deleteLink.HandleAsync(new DeleteLinkCommand(code, userId.Value), cancellationToken).ConfigureAwait(false);
        return result.Deleted ? NoContent() : NotFound();
    }

    /// <summary>Lista os cliques recentes de um link.</summary>
    [HttpGet("{code}/clicks")]
    [ProducesResponseType(typeof(ClickListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListClicks(string code, [FromQuery] DateTimeOffset? before, [FromQuery] int? limit, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null) return Unauthorized();
        var result = await listClicks.HandleAsync(new ListClicksQuery(code, userId.Value, before, limit), cancellationToken).ConfigureAwait(false);
        return result is null ? NotFound() : Ok(result);
    }

    private Guid? CurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
