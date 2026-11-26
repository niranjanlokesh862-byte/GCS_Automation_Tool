namespace GcsAutomation.Application.JapanWorkflow;

using GcsAutomation.Domain.Common;

public sealed record SubmitJapanInstructionRequest(
    string ExplicitInstructions,
    bool IncludesDestructiveCleanup,
    bool VerifiedBackupConfirmed,
    bool StudioPermissionConfirmed);

public sealed record DecideJapanWorkflowRequest(
    Guid ApprovalId,
    ApprovalDecision Decision,
    bool LeaveAsNotProcessed,
    bool HasVerifiedBackup,
    bool IsPermittedByCompanyPolicyAndStudio,
    string? Remarks);

public sealed record JapanWorkflowStatusDto(
    Guid UpdateJobId,
    string JobStatus,
    bool JapanDetectedInStudio,
    IReadOnlyList<string> DetectedJapanEntries,
    string JapanStatusLabel,
    WorkflowStepStatus StepStatus,
    bool HasApprovedJapanSop,
    string? ExplicitInstructionText,
    bool DestructiveCleanupRequested,
    bool DestructiveGatesSatisfied);
