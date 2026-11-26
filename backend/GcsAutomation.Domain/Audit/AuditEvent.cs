namespace GcsAutomation.Domain.Audit;

using GcsAutomation.Domain.Common;

/// <summary>
/// Append-only audit log entry. Updates and deletes are prohibited at application and database layers.
/// </summary>
public class AuditEvent : BaseEntity
{
    public Guid? UpdateJobId { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string ActorIdentity { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string? MetadataJson { get; set; }
    public DateTimeOffset OccurredAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
