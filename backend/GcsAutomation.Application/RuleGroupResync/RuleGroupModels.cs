namespace GcsAutomation.Application.RuleGroupResync;

using GcsAutomation.Domain.Common;

public sealed record RuleGroupEntryInput(
    string RegionOrCategoryName,
    string RuleGroupName,
    RuleGroupCategory? SuggestedCategory = null);

public sealed record InitializeRuleGroupQueueRequest(
    IReadOnlyList<RuleGroupEntryInput>? DiscoveredEntries = null);

public sealed record InspectRuleGroupRequest(
    Guid RuleGroupRecordId,
    string? ObservedAction);

public sealed record DecideRuleGroupForceResyncRequest(
    Guid RuleGroupRecordId,
    ApprovalDecision Decision,
    string? Remarks);

public sealed record RecordRuleGroupImportOutcomeRequest(
    Guid RuleGroupRecordId,
    string? ActionAfterForceResync,
    string ImportStatus,
    string FinalAction,
    bool IsDisconnectedOrInterrupted = false,
    string? ErrorDetails = null,
    string? EvidenceRelativePath = null,
    string? EvidenceSha256 = null,
    long EvidenceFileSizeBytes = 0);

public sealed record ContinueRuleGroupRegionRequest(
    Guid ApprovalId,
    ApprovalDecision Decision,
    string? Remarks);

public sealed record RuleGroupRecordDto(
    Guid Id,
    string RegionOrCategoryName,
    RuleGroupCategory Category,
    string RuleGroupName,
    int ExecutionOrder,
    string? InitialAction,
    string? ActionAfterForceResync,
    string? ImportStatus,
    string? FinalAction,
    WorkflowStepStatus StepStatus);

public sealed record RuleGroupResyncSummaryDto(
    Guid UpdateJobId,
    string JobStatus,
    IReadOnlyList<string> OrderedRegionsAndCategories,
    string? ActiveRegionOrCategory,
    bool HasPcnOrderConflict,
    string? PcnConflictMessage,
    bool DeferredPcnSubformatsReadyForPcnStep,
    IReadOnlyList<RuleGroupRecordDto> Records,
    bool AllCompleted);
