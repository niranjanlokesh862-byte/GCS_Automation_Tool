namespace GcsAutomation.WebApi.Hubs;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

[Authorize]
public sealed class JobWorkflowHub : Hub
{
    public Task JoinJobGroup(string jobId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, $"job:{jobId}");

    public Task LeaveJobGroup(string jobId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, $"job:{jobId}");
}
