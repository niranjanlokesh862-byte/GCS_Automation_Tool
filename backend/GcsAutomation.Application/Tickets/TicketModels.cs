namespace GcsAutomation.Application.Tickets;

public sealed record ParsedTicketSnippet(
    string FieldName,
    string? Value,
    string EvidenceSnippet,
    string Location,
    bool RequiresManualReview);

public sealed record TicketParseResult(
    bool IsReadable,
    string? UnreadableReason,
    IReadOnlyList<ParsedTicketSnippet> ExtractedSnippets);

public sealed record ExtractedTicketFieldDto(
    Guid Id,
    Guid UpdateJobId,
    Guid? SourceTicketDocumentId,
    string? SourceFileName,
    string FieldName,
    string? ExtractedValue,
    string? ConfirmedValue,
    string? SourceEvidenceSnippet,
    string? SourcePageOrLocation,
    bool HasConflict,
    bool RequiresReview,
    bool IsConfirmed,
    string? ConfirmedBy,
    DateTimeOffset? ConfirmedAtUtc);

public sealed record FieldConfirmationItem(
    Guid FieldId,
    string ConfirmedValue);

public sealed record ConfirmTicketAnalysisRequest(
    string CustomerClassification,
    IReadOnlyList<FieldConfirmationItem> Confirmations);

public sealed record TicketAnalysisSummaryDto(
    Guid UpdateJobId,
    string JobStatus,
    int TotalFields,
    int ConflictCount,
    int ReviewRequiredCount,
    IReadOnlyList<ExtractedTicketFieldDto> Fields);
