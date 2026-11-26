namespace GcsAutomation.Domain.Trackers;

using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.UpdateJobs;

public class TrackerDocument : AuditableEntity
{
    public Guid UpdateJobId { get; set; }
    public UpdateJob UpdateJob { get; set; } = null!;

    public string OriginalFileName { get; set; } = string.Empty;
    public string OriginalStoredPath { get; set; } = string.Empty;
    public string? WorkingCopyPath { get; set; }
    public string? CompletedCopyPath { get; set; }
    public long FileSizeBytes { get; set; }
    public string OriginalSha256Hash { get; set; } = string.Empty;
    public DocumentScanStatus ScanStatus { get; set; } = DocumentScanStatus.Pending;
    public string DiscoveredSchemaJson { get; set; } = "{}";
    public bool IsOriginalImmutable { get; set; } = true;
}

public class TrackerUpdate : AuditableEntity
{
    public Guid UpdateJobId { get; set; }
    public UpdateJob UpdateJob { get; set; } = null!;

    public Guid TrackerDocumentId { get; set; }
    public TrackerDocument TrackerDocument { get; set; } = null!;

    public string WorksheetName { get; set; } = string.Empty;
    public string CellAddress { get; set; } = string.Empty;
    public string? PreviousValue { get; set; }
    public string NewValue { get; set; } = string.Empty;
    public WorkflowStepType WorkflowStep { get; set; }
    public string? RegionCode { get; set; }
    public DateTimeOffset AppliedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
