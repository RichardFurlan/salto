using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Salto.Api.Api.Hubs;

[Authorize]
public sealed class LinksHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        var userId = Context.UserIdentifier;
        if (!string.IsNullOrWhiteSpace(userId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, Group(userId)).ConfigureAwait(false);
        }
        await base.OnConnectedAsync().ConfigureAwait(false);
    }

    public static string Group(string userId) => $"user:{userId}";
}
