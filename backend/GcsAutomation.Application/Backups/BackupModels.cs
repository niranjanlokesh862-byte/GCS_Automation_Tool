namespace GcsAutomation.Application.Backups;

using GcsAutomation.Domain.Common;

public sealed record BackupSopPolicy(
    string BackupCode,
    string DescriptionPrefix,
    string DateFormat,
    string SourceTemplateName);

public sealed record RecordRegionBackupInput(
    string RegionCode,
    string BackupCode,
    string BackupDescription,
    string SourceTemplateName,
    bool IsVerifiedInStudio,
    string CompletionResult,
    string? EvidenceRelativePath = null,
    string? EvidenceSha256 = null,
    long EvidenceFileSizeBytes = 0);

public sealed record BackupRecordDto(
    Guid Id,
    string RegionCode,
    string BackupCode,
    string BackupDescription,
    string SourceTemplateName,
    bool IsVerifiedInStudio,
    string CompletionResult,
    DateTimeOffset? BackedUpAtUtc,
    Guid? EvidenceFileId);

public sealed record BackupSummaryDto(
    Guid UpdateJobId,
    string JobStatus,
    BackupSopPolicy? ConfiguredPolicy,
    IReadOnlyList<string> ApplicableRegions,
    IReadOnlyList<BackupRecordDto> Backups,
    bool AllApplicableRegionsVerified);

public sealed record ConfirmBackupsRequest(
    ApprovalDecision Decision,
    string? Remarks);

/// <summary>
/// Configurable Playwright selectors for Authoring -> Power Designer (zero fabricated defaults).
/// </summary>
public sealed class PowerDesignerSelectorProfile
{
    public string? PowerDesignerNavSelector { get; set; }
    public string? RegionSelectSelector { get; set; }
    public string? ContinueButtonSelector { get; set; }
    public string? FormatSubformatNavSelector { get; set; }
    public string? NewSubformatButtonSelector { get; set; }
    public string? BackupCodeInputSelector { get; set; }
    public string? DescriptionInputSelector { get; set; }
    public string? CopyFromTemplateSelector { get; set; }
    public string? CreateAllSectionsButtonSelector { get; set; }
    public string? SaveButtonSelector { get; set; }
    public string? BackupVerificationListSelector { get; set; }

    public bool HasRequiredSelectors =>
        !string.IsNullOrWhiteSpace(RegionSelectSelector)
        && !string.IsNullOrWhiteSpace(NewSubformatButtonSelector)
        && !string.IsNullOrWhiteSpace(BackupCodeInputSelector)
        && !string.IsNullOrWhiteSpace(DescriptionInputSelector)
        && !string.IsNullOrWhiteSpace(SaveButtonSelector)
        && !string.IsNullOrWhiteSpace(BackupVerificationListSelector);
}
