using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Salto.Api.Application.Auth.Commands.Login;
using Salto.Api.Application.Auth.Commands.Register;
using Salto.Api.Application.Auth.Queries.Me;

namespace Salto.Api.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
[Tags("Auth")]
public sealed class AuthController(RegisterHandler register, LoginHandler login, MeHandler me) : ControllerBase
{
    public sealed record AuthRequest(string? Username, string? Password);
    public sealed record AuthResponse(string Token, Guid UserId, string Username);

    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] AuthRequest request, CancellationToken cancellationToken)
    {
        var result = await register.HandleAsync(new RegisterCommand(request.Username, request.Password), cancellationToken).ConfigureAwait(false);
        return result.Success
            ? Ok(new AuthResponse(result.Token!, result.User!.Id, result.User.Username))
            : Problem(title: "Não foi possível cadastrar.", detail: result.Error, statusCode: StatusCodes.Status400BadRequest);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] AuthRequest request, CancellationToken cancellationToken)
    {
        var result = await login.HandleAsync(new LoginCommand(request.Username, request.Password), cancellationToken).ConfigureAwait(false);
        return result.Success
            ? Ok(new AuthResponse(result.Token!, result.User!.Id, result.User.Username))
            : Problem(title: "Falha no login.", detail: result.Error, statusCode: StatusCodes.Status401Unauthorized);
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(AuthUserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null) return Unauthorized();
        var user = await me.HandleAsync(new MeQuery(userId.Value), cancellationToken).ConfigureAwait(false);
        return user is null ? Unauthorized() : Ok(new AuthUserResponse(user.Id, user.Username));
    }

    public sealed record AuthUserResponse(Guid UserId, string Username);

    private Guid? CurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
