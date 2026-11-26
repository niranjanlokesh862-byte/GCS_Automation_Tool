namespace GcsAutomation.Domain.PreChecks;

using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.UpdateJobs;

public class StudioVersionCheck : AuditableEntity
{
    public Guid UpdateJobId { get; set; }
    public UpdateJob UpdateJob { get; set; } = null!;

    public string? DetectedVersion { get; set; }
    public string? DetectedPatch { get; set; }
    public string? ExpectedVersion { get; set; }
    public CheckStatus Status { get; set; } = CheckStatus.NotVerified;
    public string? Details { get; set; }
}

public class ChemAdvisorCheck : AuditableEntity
{
    public Guid UpdateJobId { get; set; }
    public UpdateJob UpdateJob { get; set; } = null!;

    public string? DetectedQuarterRelease { get; set; }
    public string? TicketTargetQuarter { get; set; }
    public CheckStatus Status { get; set; } = CheckStatus.NotVerified;
    public string? Details { get; set; }
}

public class PreCheckResult : AuditableEntity
{
    public Guid UpdateJobId { get; set; }
    public UpdateJob UpdateJob { get; set; } = null!;

    public string CheckCategory { get; set; } = string.Empty;
    public string CheckName { get; set; } = string.Empty;
    public string? ExpectedValue { get; set; }
    public string? DetectedValue { get; set; }
    public CheckStatus Status { get; set; } = CheckStatus.NotVerified;
    public bool RequiresEmployeeAction { get; set; }
    public string? Remarks { get; set; }
}
