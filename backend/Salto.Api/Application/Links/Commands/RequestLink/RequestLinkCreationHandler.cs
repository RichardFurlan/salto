using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Salto.Api.Application.Abstractions.Messaging;
using Salto.Api.Application.Abstractions.Persistence;
using Salto.Api.Domain.Links;

namespace Salto.Api.Application.Links.Commands.RequestLink;

public sealed record RequestLinkCommand(Guid UserId, string? LongUrl);

public sealed record RequestLinkResult(bool Accepted, Guid? RequestId, string? Status, string? Error)
{
    public static RequestLinkResult Ok(Guid requestId) => new(true, requestId, "pending", null);
    public static RequestLinkResult Fail(string error) => new(false, null, null, error);
}

/// <summary>
/// Criação assíncrona: persiste o pedido como pendente e publica comando no RabbitMQ.
/// O consumer valida e materializa o link.
/// </summary>
public sealed class RequestLinkCreationHandler(
    ILinkRequestRepository requests,
    ILinkCreationPublisher publisher,
    TimeProvider timeProvider,
    ILogger<RequestLinkCreationHandler> logger)
{
    public async Task<RequestLinkResult> HandleAsync(RequestLinkCommand command, CancellationToken cancellationToken = default)
    {
        var rawUrl = command.LongUrl?.Trim();
        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            return RequestLinkResult.Fail("Informe uma URL.");
        }

        if (rawUrl.Length > DestinationUrl.MaxLength)
        {
            return RequestLinkResult.Fail($"A URL deve ter no máximo {DestinationUrl.MaxLength} caracteres.");
        }

        var now = timeProvider.GetUtcNow();
        var request = LinkRequest.Pending(Guid.NewGuid(), command.UserId, rawUrl, now);
        await requests.AddAsync(request, cancellationToken).ConfigureAwait(false);

        var published = await publisher.PublishAsync(
            new CreateLinkCommandMessage(request.Id, request.UserId, rawUrl, now),
            cancellationToken).ConfigureAwait(false);

        if (!published)
        {
            // Mantém o pedido como pendente/falho? melhor marcar falha explícita para o usuário ver.
            request.MarkFailed("Não foi possível enfileirar a solicitação no momento.", timeProvider.GetUtcNow());
            await requests.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            logger.LogWarning("Solicitação de link não enfileirada. requestId={RequestId}", request.Id);
            return RequestLinkResult.Fail("Não foi possível enfileirar a solicitação no momento. Tente novamente.");
        }

        return RequestLinkResult.Ok(request.Id);
    }
}

