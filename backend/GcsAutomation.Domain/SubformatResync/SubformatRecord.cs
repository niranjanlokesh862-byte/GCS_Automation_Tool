namespace GcsAutomation.Domain.SubformatResync;

using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Evidence;
using GcsAutomation.Domain.UpdateJobs;

public class SubformatRecord : AuditableEntity
{
    public Guid UpdateJobId { get; set; }
    public UpdateJob UpdateJob { get; set; } = null!;

    public string RegionCode { get; set; } = string.Empty;
    public SubformatItemType ItemType { get; set; }
    public string ItemDescription { get; set; } = string.Empty;
    public int ExecutionOrder { get; set; }
    public string? InitialAction { get; set; }
    public string? ActionAfterForceResync { get; set; }
    public string? ImportStatus { get; set; }
    public string? FinalAction { get; set; }
    public bool IsPresentInStudio { get; set; } = true;
    public bool IsDeferredForRuleGroup { get; set; }
    public bool IsJapanExcluded { get; set; }
    public WorkflowStepStatus StepStatus { get; set; } = WorkflowStepStatus.Pending;

    public Guid? EvidenceFileId { get; set; }
    public EvidenceFile? EvidenceFile { get; set; }
}
