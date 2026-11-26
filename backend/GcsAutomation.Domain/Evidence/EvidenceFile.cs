namespace GcsAutomation.Domain.Evidence;

using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.UpdateJobs;

public class EvidenceFile : AuditableEntity
{
    public Guid UpdateJobId { get; set; }
    public UpdateJob UpdateJob { get; set; } = null!;

    public string EvidenceType { get; set; } = string.Empty;
    public string? RegionCode { get; set; }
    public string? RelatedRecordName { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string StoredRelativePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string Sha256Hash { get; set; } = string.Empty;
    public bool IsSecretMasked { get; set; } = true;
    public DateTimeOffset CapturedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
