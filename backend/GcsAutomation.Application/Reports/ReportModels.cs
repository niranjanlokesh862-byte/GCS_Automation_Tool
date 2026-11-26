namespace GcsAutomation.Application.Reports;

using GcsAutomation.Application.RuleGroupResync;
using GcsAutomation.Application.SubformatResync;
using GcsAutomation.Domain.Common;

public sealed record JobSummaryReportDto(
    Guid UpdateJobId,
    string JobReferenceNumber,
    string CustomerName,
    string CustomerCode,
    string EnvironmentType,
    string CustomerClassification,
    string TicketNumber,
    string RequestedQuarter,
    string StudioUrl,
    string JobStatus,
    string? StatusReason,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    bool HasCompletedTrackerCopy,
    string? CompletedTrackerFileName);

public sealed record RegionCompletionReportRow(
    string RegionOrCategory,
    string Category,
    bool BackupVerified,
    string SubformatProgress,
    string RuleGroupProgress,
    string Notes);

public sealed record PendingBlockedItemDto(
    string SourceArea,
    string ItemName,
    string Status,
    string Reason);

public sealed record EvidenceIndexItemDto(
    Guid Id,
    string EvidenceType,
    string? RegionCode,
    string? RelatedRecordName,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    string Sha256Hash,
    bool IsSecretMasked,
    DateTimeOffset CapturedAtUtc);

public sealed record AuditHistoryItemDto(
    Guid Id,
    string CorrelationId,
    string EventType,
    string ActorIdentity,
    string EntityName,
    string? EntityId,
    string Summary,
    DateTimeOffset OccurredAtUtc);

public sealed record JobReportPackageDto(
    JobSummaryReportDto JobSummary,
    IReadOnlyList<RegionCompletionReportRow> RegionReport,
    IReadOnlyList<SubformatRecordDto> SubformatReport,
    IReadOnlyList<RuleGroupRecordDto> RuleGroupReport,
    IReadOnlyList<PendingBlockedItemDto> PendingAndBlockedItems,
    IReadOnlyList<EvidenceIndexItemDto> EvidenceIndex,
    IReadOnlyList<AuditHistoryItemDto> AuditHistory);

public sealed record FinalApprovalRequest(
    ApprovalDecision Decision,
    string? Remarks);
