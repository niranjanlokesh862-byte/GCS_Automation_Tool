namespace GcsAutomation.WebApi.Services;

using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.Common.Models;
using GcsAutomation.WebApi.Hubs;
using Microsoft.AspNetCore.SignalR;

/// <summary>
/// Publishes job progress and approval prompts via SignalR after scrubbing any accidental secret patterns.
/// </summary>
public sealed class SignalRWorkflowNotificationPublisher : IWorkflowNotificationPublisher
{
    private readonly IHubContext<JobWorkflowHub> _hubContext;
    private readonly ISecretRedactor _secretRedactor;

    public SignalRWorkflowNotificationPublisher(
        IHubContext<JobWorkflowHub> hubContext,
        ISecretRedactor secretRedactor)
    {
        _hubContext = hubContext;
        _secretRedactor = secretRedactor;
    }

    public async Task PublishJobUpdateAsync(WorkflowNotificationDto notification, CancellationToken cancellationToken = default)
    {
        var sanitized = notification with
        {
            Message = _secretRedactor.Redact(notification.Message),
            Status = _secretRedactor.Redact(notification.Status)
        };

        await _hubContext.Clients.Group($"job:{sanitized.UpdateJobId}")
            .SendAsync("JobUpdated", sanitized, cancellationToken);

        await _hubContext.Clients.All
            .SendAsync("DashboardUpdated", sanitized, cancellationToken);
    }
}
