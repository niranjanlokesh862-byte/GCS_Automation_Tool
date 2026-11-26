namespace GcsAutomation.Domain.Tickets;

using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.UpdateJobs;

public class TicketDocument : AuditableEntity
{
    public Guid UpdateJobId { get; set; }
    public UpdateJob UpdateJob { get; set; } = null!;

    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredRelativePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string FileExtension { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string Sha256Hash { get; set; } = string.Empty;
    public DocumentScanStatus ScanStatus { get; set; } = DocumentScanStatus.Pending;
    public bool IsImmutable { get; set; } = true;
}

public class ExtractedTicketField : AuditableEntity
{
    public Guid UpdateJobId { get; set; }
    public UpdateJob UpdateJob { get; set; } = null!;

    public Guid? SourceTicketDocumentId { get; set; }
    public TicketDocument? SourceTicketDocument { get; set; }

    public string FieldName { get; set; } = string.Empty;
    public string? ExtractedValue { get; set; }
    public string? ConfirmedValue { get; set; }
    public string? SourceEvidenceSnippet { get; set; }
    public string? SourcePageOrLocation { get; set; }
    public bool HasConflict { get; set; }
    public bool RequiresReview { get; set; }
    public bool IsConfirmed { get; set; }
    public string? ConfirmedBy { get; set; }
    public DateTimeOffset? ConfirmedAtUtc { get; set; }
}
