using MaturaGenerator.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace MaturaGenerator.Hubs;

[Authorize]
public class MatchHub(IMatchService matchService) : Hub
{
    public async Task JoinQueue()
    {
        var userId = Context.UserIdentifier;
        var username = Context.User?.Identity?.Name ?? "Играч";
        if (string.IsNullOrEmpty(userId))
        {
            return;
        }

        await matchService.JoinQueueAsync(userId, username, Context.ConnectionId);
    }

    public Task LeaveQueue()
    {
        var userId = Context.UserIdentifier;
        if (!string.IsNullOrEmpty(userId))
        {
            matchService.LeaveQueue(userId);
        }

        return Task.CompletedTask;
    }

    public async Task JoinMatchGroup(Guid matchId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, GetGroupName(matchId));
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.UserIdentifier;
        if (!string.IsNullOrEmpty(userId))
        {
            matchService.LeaveQueue(userId, Context.ConnectionId);
        }

        return base.OnDisconnectedAsync(exception);
    }

    public static string GetGroupName(Guid matchId) => $"match-{matchId}";
}
