namespace GcsAutomation.Application.StudioSessions;

using GcsAutomation.Domain.Common;

public sealed record StudioUrlValidationResult(
    bool IsAllowed,
    string? NormalizedUrl,
    string? RejectionReason);

public sealed record ConnectStudioRequest(
    string StudioUrl,
    string Username,
    string Password);

public sealed record ValidateStudioUrlRequest(string StudioUrl);

public sealed record ConfirmMfaRequest(string? Remarks);

public sealed record DisconnectStudioRequest(string? Reason);

public sealed record StudioSessionStatusDto(
    Guid Id,
    Guid UpdateJobId,
    string TargetStudioUrl,
    StudioSessionState SessionState,
    bool MfaRequired,
    DateTimeOffset? MfaPromptedAtUtc,
    DateTimeOffset? MfaCompletedAtUtc,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset? EndedAtUtc,
    string? TerminationReason,
    string JobStatus);

/// <summary>
/// Configurable Studio page selectors loaded from central configuration/database.
/// Never hardcode WERCS Studio selectors in source code.
/// </summary>
public sealed class StudioLoginSelectorProfile
{
    public string? UsernameSelector { get; set; }
    public string? PasswordSelector { get; set; }
    public string? SubmitSelector { get; set; }
    public string? MfaIndicatorSelector { get; set; }
    public string? AuthenticatedHomeSelector { get; set; }
    public string? LoginErrorSelector { get; set; }
    public string? ExpectedPageTitleContains { get; set; }

    public bool HasLoginSelectors =>
        !string.IsNullOrWhiteSpace(UsernameSelector)
        && !string.IsNullOrWhiteSpace(PasswordSelector)
        && !string.IsNullOrWhiteSpace(SubmitSelector);
}

public sealed record StudioAutomationOutcome(
    StudioSessionState ResultingState,
    bool MfaRequired,
    string? Message,
    string? DiagnosticScreenshotPath);
