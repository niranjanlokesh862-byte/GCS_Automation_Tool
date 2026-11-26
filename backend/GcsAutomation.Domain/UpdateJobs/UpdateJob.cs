namespace GcsAutomation.Domain.UpdateJobs;

using GcsAutomation.Domain.Approvals;
using GcsAutomation.Domain.Backups;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Customers;
using GcsAutomation.Domain.Evidence;
using GcsAutomation.Domain.PreChecks;
using GcsAutomation.Domain.Regions;
using GcsAutomation.Domain.RuleGroupResync;
using GcsAutomation.Domain.StudioSessions;
using GcsAutomation.Domain.SubformatResync;
using GcsAutomation.Domain.Tickets;
using GcsAutomation.Domain.Trackers;

public class UpdateJob : AuditableEntity
{
    public string JobReferenceNumber { get; set; } = string.Empty;

    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public Guid CustomerEnvironmentId { get; set; }
    public CustomerEnvironment CustomerEnvironment { get; set; } = null!;

    public Guid AssignedEmployeeId { get; set; }
    public User AssignedEmployee { get; set; } = null!;

    public EnvironmentType EnvironmentType { get; set; }
    public CustomerClassification CustomerClassification { get; set; } = CustomerClassification.Unknown;
    public string TicketNumber { get; set; } = string.Empty;
    public string RequestedQuarter { get; set; } = string.Empty;
    public string StudioUrl { get; set; } = string.Empty;
    public int? ExpectedRegionCount { get; set; }
    public JobStatus Status { get; set; } = JobStatus.Draft;
    public string? StatusReason { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }

    public ICollection<TicketDocument> TicketDocuments { get; set; } = new List<TicketDocument>();
    public ICollection<TrackerDocument> TrackerDocuments { get; set; } = new List<TrackerDocument>();
    public ICollection<RegionInstructionDocument> RegionInstructionDocuments { get; set; } = new List<RegionInstructionDocument>();
    public ICollection<ExtractedTicketField> ExtractedTicketFields { get; set; } = new List<ExtractedTicketField>();
    public ICollection<StudioSessionMetadata> StudioSessions { get; set; } = new List<StudioSessionMetadata>();
    public ICollection<StudioVersionCheck> StudioVersionChecks { get; set; } = new List<StudioVersionCheck>();
    public ICollection<ChemAdvisorCheck> ChemAdvisorChecks { get; set; } = new List<ChemAdvisorCheck>();
    public ICollection<RegionDiscovery> RegionDiscoveries { get; set; } = new List<RegionDiscovery>();
    public ICollection<PreCheckResult> PreCheckResults { get; set; } = new List<PreCheckResult>();
    public ICollection<BackupRecord> BackupRecords { get; set; } = new List<BackupRecord>();
    public ICollection<SubformatRecord> SubformatRecords { get; set; } = new List<SubformatRecord>();
    public ICollection<RuleGroupRecord> RuleGroupRecords { get; set; } = new List<RuleGroupRecord>();
    public ICollection<WorkflowStep> WorkflowSteps { get; set; } = new List<WorkflowStep>();
    public ICollection<WorkflowApproval> WorkflowApprovals { get; set; } = new List<WorkflowApproval>();
    public ICollection<ForceResyncApproval> ForceResyncApprovals { get; set; } = new List<ForceResyncApproval>();
    public ICollection<ExecutionAttempt> ExecutionAttempts { get; set; } = new List<ExecutionAttempt>();
    public ICollection<EvidenceFile> EvidenceFiles { get; set; } = new List<EvidenceFile>();
    public ICollection<TrackerUpdate> TrackerUpdates { get; set; } = new List<TrackerUpdate>();
}

public class ExecutionAttempt : AuditableEntity
{
    public Guid UpdateJobId { get; set; }
    public UpdateJob UpdateJob { get; set; } = null!;

    public Guid WorkflowStepId { get; set; }
    public WorkflowStep WorkflowStep { get; set; } = null!;

    public string IdempotencyKey { get; set; } = string.Empty;
    public int AttemptNumber { get; set; }
    public string OperationName { get; set; } = string.Empty;
    public string TargetRecordKey { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public bool RequiresReconciliation { get; set; }
    public string? ErrorDetails { get; set; }
    public DateTimeOffset StartedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? FinishedAtUtc { get; set; }
}
