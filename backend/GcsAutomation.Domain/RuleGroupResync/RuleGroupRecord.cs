namespace GcsAutomation.Domain.RuleGroupResync;

using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Evidence;
using GcsAutomation.Domain.UpdateJobs;

public class RuleGroupRecord : AuditableEntity
{
    public Guid UpdateJobId { get; set; }
    public UpdateJob UpdateJob { get; set; } = null!;

    public string RegionOrCategoryName { get; set; } = string.Empty;
    public RuleGroupCategory Category { get; set; } = RuleGroupCategory.Unclassified;
    public string RuleGroupName { get; set; } = string.Empty;
    public int ExecutionOrder { get; set; }
    public string? InitialAction { get; set; }
    public string? ActionAfterForceResync { get; set; }
    public string? ImportStatus { get; set; }
    public string? FinalAction { get; set; }
    public bool IsJapanExcluded { get; set; }
    public WorkflowStepStatus StepStatus { get; set; } = WorkflowStepStatus.Pending;

    public Guid? EvidenceFileId { get; set; }
    public EvidenceFile? EvidenceFile { get; set; }
}
