namespace GcsAutomation.Domain.StudioSessions;

using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Customers;
using GcsAutomation.Domain.UpdateJobs;

/// <summary>
/// Tracks Studio browser session lifecycle metadata only.
/// Strictly prohibits persisting passwords, OTPs, cookies, or auth tokens.
/// </summary>
public class StudioSessionMetadata : AuditableEntity
{
    public Guid UpdateJobId { get; set; }
    public UpdateJob UpdateJob { get; set; } = null!;

    public Guid CustomerEnvironmentId { get; set; }
    public CustomerEnvironment CustomerEnvironment { get; set; } = null!;

    public string TargetStudioUrl { get; set; } = string.Empty;
    public StudioSessionState SessionState { get; set; } = StudioSessionState.Initialized;
    public bool MfaRequired { get; set; }
    public DateTimeOffset? MfaPromptedAtUtc { get; set; }
    public DateTimeOffset? MfaCompletedAtUtc { get; set; }
    public DateTimeOffset StartedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? EndedAtUtc { get; set; }
    public string? TerminationReason { get; set; }
}
