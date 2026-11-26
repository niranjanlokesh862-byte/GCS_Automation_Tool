namespace GcsAutomation.Infrastructure.Audit;

using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Domain.Audit;
using GcsAutomation.Infrastructure.Persistence;

public sealed class AuditService : IAuditService
{
    private readonly GcsDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly ISecretRedactor _secretRedactor;

    public AuditService(
        GcsDbContext db,
        ICurrentUserService currentUser,
        ISecretRedactor secretRedactor)
    {
        _db = db;
        _currentUser = currentUser;
        _secretRedactor = secretRedactor;
    }

    public async Task RecordAsync(
        Guid? updateJobId,
        string eventType,
        string entityName,
        string? entityId,
        string summary,
        string? metadataJson = null,
        CancellationToken cancellationToken = default)
    {
        var actor = string.IsNullOrWhiteSpace(_currentUser.UserName) ? "system" : _currentUser.UserName;
        var entry = new AuditEvent
        {
            UpdateJobId = updateJobId,
            CorrelationId = System.Diagnostics.Activity.Current?.Id ?? Guid.NewGuid().ToString("N"),
            EventType = eventType,
            ActorIdentity = actor,
            EntityName = entityName,
            EntityId = entityId,
            Summary = _secretRedactor.Redact(summary),
            MetadataJson = metadataJson is null ? null : _secretRedactor.Redact(metadataJson),
            OccurredAtUtc = DateTimeOffset.UtcNow
        };

        await _db.AuditEvents.AddAsync(entry, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
