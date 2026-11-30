using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using TaskManagement.API.Extensions;

namespace TaskManagement.API.Hubs;

[Authorize]
public class TaskHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        var me = Context.User!.ToCurrentUser();
        await Groups.AddToGroupAsync(Context.ConnectionId, $"user-{me.Id}");
        if (me.IsAdmin) await Groups.AddToGroupAsync(Context.ConnectionId, "admins");
        await base.OnConnectedAsync();
    }
}