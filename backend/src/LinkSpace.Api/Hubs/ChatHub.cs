using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;

namespace LinkSpace.Api.Hubs;

public sealed class ChatHub(IUserConnectionRegistry connections) : Hub
{
    public override async Task OnConnectedAsync()
    {
        var userId = long.Parse(Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (!connections.TryRegister(userId, Context.ConnectionId, Context.Abort))
        {
            Context.Abort();
            return;
        }

        await base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        connections.Remove(Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }
}
