namespace GcsAutomation.Domain.Backups;

using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Evidence;
using GcsAutomation.Domain.UpdateJobs;

public class BackupRecord : AuditableEntity
{
    public Guid UpdateJobId { get; set; }
    public UpdateJob UpdateJob { get; set; } = null!;

    public string RegionCode { get; set; } = string.Empty;
    public string BackupCode { get; set; } = string.Empty;
    public string BackupDescription { get; set; } = string.Empty;
    public string SourceTemplateName { get; set; } = string.Empty;
    public bool IsVerifiedInStudio { get; set; }
    public string CompletionResult { get; set; } = string.Empty;
    public DateTimeOffset? BackedUpAtUtc { get; set; }

    public Guid? EvidenceFileId { get; set; }
    public EvidenceFile? EvidenceFile { get; set; }
}
