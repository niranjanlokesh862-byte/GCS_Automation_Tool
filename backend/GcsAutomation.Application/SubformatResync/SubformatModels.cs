namespace GcsAutomation.Application.SubformatResync;

using GcsAutomation.Domain.Common;

public sealed record InitializeSubformatQueueRequest(
    IReadOnlyList<string>? ObservedPcnSubformats = null);

public sealed record InspectSubformatItemRequest(
    string RegionCode,
    SubformatItemType ItemType,
    string ItemDescription,
    bool IsPresentInStudio,
    string? ObservedAction);

public sealed record DecideForceResyncRequest(
    Guid SubformatRecordId,
    ApprovalDecision Decision,
    string? Remarks);

public sealed record RecordSubformatImportOutcomeRequest(
    Guid SubformatRecordId,
    string? ActionAfterForceResync,
    string ImportStatus,
    string FinalAction,
    bool IsDisconnectedOrInterrupted = false,
    string? ErrorDetails = null,
    string? EvidenceRelativePath = null,
    string? EvidenceSha256 = null,
    long EvidenceFileSizeBytes = 0);

public sealed record ContinueSubformatCheckpointRequest(
    Guid ApprovalId,
    ApprovalDecision Decision,
    string? Remarks);

public sealed record SubformatRecordDto(
    Guid Id,
    string RegionCode,
    SubformatItemType ItemType,
    string ItemDescription,
    int ExecutionOrder,
    string? InitialAction,
    string? ActionAfterForceResync,
    string? ImportStatus,
    string? FinalAction,
    bool IsPresentInStudio,
    bool IsDeferredForRuleGroup,
    WorkflowStepStatus StepStatus);

public sealed record SubformatResyncSummaryDto(
    Guid UpdateJobId,
    string JobStatus,
    IReadOnlyList<string> StandardRegions,
    string? ActiveRegion,
    IReadOnlyList<SubformatRecordDto> Records,
    IReadOnlyList<SubformatRecordDto> DeferredPcnRecords,
    bool AllStandardRegionsCompleted);

/// <summary>
/// Configurable Playwright selectors for Subformat from GCS &amp; shared Import Workflow (zero fabricated defaults).
/// </summary>
public sealed class ImportWorkflowSelectorProfile
{
    public string? NavigationSelector { get; set; }
    public string? RegionSelectSelector { get; set; }
    public string? DescriptionFilterInputSelector { get; set; }
    public string? FilterApplyButtonSelector { get; set; }
    public string? RowItemSelector { get; set; }
    public string? RowActionCellSelector { get; set; }
    public string? ForceResyncButtonSelector { get; set; }
    public string? SelectRecordCheckboxOrLinkSelector { get; set; }

    public string? CheckAllRebuildButtonSelector { get; set; }
    public string? ConfirmRebuildModalOkSelector { get; set; }
    public string? CheckAllUseExistingButtonSelector { get; set; }
    public string? CompleteButtonSelector { get; set; }
    public string? ImportStatusTextSelector { get; set; }
    public string? NextButtonSelector { get; set; }
    public string? BackToImportContentButtonSelector { get; set; }

    public bool HasImportSequenceSelectors =>
        !string.IsNullOrWhiteSpace(CheckAllRebuildButtonSelector)
        && !string.IsNullOrWhiteSpace(CheckAllUseExistingButtonSelector)
        && !string.IsNullOrWhiteSpace(CompleteButtonSelector)
        && !string.IsNullOrWhiteSpace(ImportStatusTextSelector)
        && !string.IsNullOrWhiteSpace(NextButtonSelector)
        && !string.IsNullOrWhiteSpace(BackToImportContentButtonSelector);
}
