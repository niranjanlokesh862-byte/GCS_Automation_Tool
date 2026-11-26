namespace GcsAutomation.Application.PreChecks;

using GcsAutomation.Domain.Common;

public sealed record RegionClassificationRule(
    string Pattern,
    RegionCategory Category,
    bool IsMatchExact = false);

public sealed record DiscoveredRegionEntryInput(
    string SourceScreen,
    string RegionCodeOrName,
    RegionCategory? SuggestedCategory = null,
    string? Notes = null);

public sealed record StudioPreCheckObservation(
    string? DetectedStudioVersion,
    string? DetectedStudioPatch,
    bool StudioVersionAccessible,
    string? DetectedChemAdvisorQuarter,
    bool ChemAdvisorAccessible,
    IReadOnlyList<DiscoveredRegionEntryInput> SubformatEntries,
    bool SubformatScreenAccessible,
    IReadOnlyList<DiscoveredRegionEntryInput> RuleGroupEntries,
    bool RuleGroupScreenAccessible,
    string? DiagnosticNotes = null);

public sealed record StudioVersionCheckDto(
    string? DetectedVersion,
    string? DetectedPatch,
    string? ExpectedVersion,
    CheckStatus Status,
    string? Details);

public sealed record ChemAdvisorCheckDto(
    string? DetectedQuarterRelease,
    string? TicketTargetQuarter,
    CheckStatus Status,
    string? Details);

public sealed record RegionDiscoveryDto(
    Guid Id,
    string SourceScreen,
    string RegionCodeOrName,
    RegionCategory Category,
    bool IsJapan,
    bool IsIncludedInStandardResync,
    bool IsConfirmedByEmployee,
    string? Notes);

public sealed record PreCheckItemDto(
    Guid Id,
    string CheckCategory,
    string CheckName,
    string? ExpectedValue,
    string? DetectedValue,
    CheckStatus Status,
    bool RequiresEmployeeAction,
    string? Remarks);

public sealed record PreCheckSummaryDto(
    Guid UpdateJobId,
    string JobStatus,
    StudioVersionCheckDto? StudioVersion,
    ChemAdvisorCheckDto? ChemAdvisor,
    int? ExpectedRegionCount,
    int DetectedGeographicalRegionCount,
    bool HasRegionMismatch,
    CheckStatus JapanStatus,
    CheckStatus TransportationStatus,
    CheckStatus PcnStatus,
    bool PcnDetectedForDeferral,
    IReadOnlyList<RegionDiscoveryDto> DiscoveredRegions,
    IReadOnlyList<PreCheckItemDto> Checks,
    bool RequiresEmployeeApproval);

public sealed record ConfirmRegionsRequest(
    IReadOnlyList<RegionOverrideItem> Overrides,
    string? Remarks);

public sealed record RegionOverrideItem(
    Guid RegionDiscoveryId,
    RegionCategory Category,
    bool Confirm);

public sealed record PreCheckApprovalRequest(
    ApprovalDecision Decision,
    string? Remarks);

/// <summary>
/// Configurable Playwright selectors for Pre-Check Studio screens (zero fabricated defaults).
/// </summary>
public sealed class PreCheckSelectorProfile
{
    public string? HelpMenuSelector { get; set; }
    public string? AboutMenuSelector { get; set; }
    public string? VersionTextSelector { get; set; }
    public string? PatchTextSelector { get; set; }

    public string? RegLoaderNavSelector { get; set; }
    public string? ChemAdvisorQuarterSelector { get; set; }

    public string? SubformatNavSelector { get; set; }
    public string? SubformatRegionOptionSelector { get; set; }

    public string? RuleGroupNavSelector { get; set; }
    public string? RuleGroupEntrySelector { get; set; }
}
