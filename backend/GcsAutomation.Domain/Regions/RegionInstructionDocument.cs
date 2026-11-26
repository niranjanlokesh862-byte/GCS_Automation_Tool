namespace GcsAutomation.Domain.Regions;

using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.UpdateJobs;

public class RegionInstructionDocument : AuditableEntity
{
    public Guid UpdateJobId { get; set; }
    public UpdateJob UpdateJob { get; set; } = null!;

    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredRelativePath { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string Sha256Hash { get; set; } = string.Empty;
    public DocumentScanStatus ScanStatus { get; set; } = DocumentScanStatus.Pending;
    public string ParsedInstructionsJson { get; set; } = "{}";
    public bool IsImmutable { get; set; } = true;
}

public class RegionDiscovery : AuditableEntity
{
    public Guid UpdateJobId { get; set; }
    public UpdateJob UpdateJob { get; set; } = null!;

    public string SourceScreen { get; set; } = string.Empty;
    public string RegionCodeOrName { get; set; } = string.Empty;
    public RegionCategory Category { get; set; } = RegionCategory.Unclassified;
    public bool IsJapan { get; set; }
    public bool IsIncludedInStandardResync { get; set; }
    public bool IsConfirmedByEmployee { get; set; }
    public string? Notes { get; set; }
}
