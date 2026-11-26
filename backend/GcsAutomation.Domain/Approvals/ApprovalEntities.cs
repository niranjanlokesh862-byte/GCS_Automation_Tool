namespace GcsAutomation.Domain.Approvals;

using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Evidence;
using GcsAutomation.Domain.UpdateJobs;

public class WorkflowStep : AuditableEntity
{
    public Guid UpdateJobId { get; set; }
    public UpdateJob UpdateJob { get; set; } = null!;

    public WorkflowStepType StepType { get; set; }
    public string StepName { get; set; } = string.Empty;
    public int SequenceOrder { get; set; }
    public string? RegionCode { get; set; }
    public WorkflowStepStatus Status { get; set; } = WorkflowStepStatus.Pending;
    public DateTimeOffset? StartedAtUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public string? Notes { get; set; }

    public ICollection<ExecutionAttempt> ExecutionAttempts { get; set; } = new List<ExecutionAttempt>();
}

public class WorkflowApproval : AuditableEntity
{
    public Guid UpdateJobId { get; set; }
    public UpdateJob UpdateJob { get; set; } = null!;

    public Guid? WorkflowStepId { get; set; }
    public WorkflowStep? WorkflowStep { get; set; }

    public ApprovalType ApprovalType { get; set; }
    public string PromptTitle { get; set; } = string.Empty;
    public string PromptMessage { get; set; } = string.Empty;
    public string RequestedBy { get; set; } = string.Empty;
    public DateTimeOffset RequestedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public ApprovalDecision Decision { get; set; } = ApprovalDecision.Pending;
    public string? DecidedBy { get; set; }
    public DateTimeOffset? DecidedAtUtc { get; set; }
    public string? EmployeeRemarks { get; set; }
    public string? RelatedStudioRecord { get; set; }

    public Guid? EvidenceFileId { get; set; }
    public EvidenceFile? EvidenceFile { get; set; }
}

public class ForceResyncApproval : AuditableEntity
{
    public Guid UpdateJobId { get; set; }
    public UpdateJob UpdateJob { get; set; } = null!;

    public Guid WorkflowApprovalId { get; set; }
    public WorkflowApproval WorkflowApproval { get; set; } = null!;

    public string ModuleName { get; set; } = string.Empty;
    public string RegionCode { get; set; } = string.Empty;
    public string RecordName { get; set; } = string.Empty;
    public string ObservedActionBefore { get; set; } = string.Empty;
    public ApprovalDecision Decision { get; set; } = ApprovalDecision.Pending;
    public string? ObservedActionAfter { get; set; }
    public DateTimeOffset? ExecutedAtUtc { get; set; }
}
