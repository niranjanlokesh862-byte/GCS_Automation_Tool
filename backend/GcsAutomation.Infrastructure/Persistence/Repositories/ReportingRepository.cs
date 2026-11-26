namespace GcsAutomation.Infrastructure.Persistence.Repositories;

using GcsAutomation.Application.Reports;
using GcsAutomation.Domain.Audit;
using GcsAutomation.Domain.Evidence;
using Microsoft.EntityFrameworkCore;

public sealed class ReportingRepository : IReportingRepository
{
    private readonly GcsDbContext _db;

    public ReportingRepository(GcsDbContext db) => _db = db;

    public async Task<IReadOnlyList<EvidenceFile>> ListEvidenceForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
        await _db.EvidenceFiles.AsNoTracking()
            .Where(e => e.UpdateJobId == updateJobId)
            .OrderBy(e => e.CapturedAtUtc)
            .ToListAsync(cancellationToken);

    public Task<EvidenceFile?> GetEvidenceByIdAsync(Guid evidenceId, CancellationToken cancellationToken = default) =>
        _db.EvidenceFiles.AsNoTracking().FirstOrDefaultAsync(e => e.Id == evidenceId, cancellationToken);

    public async Task<IReadOnlyList<AuditEvent>> ListAuditForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
        await _db.AuditEvents.AsNoTracking()
            .Where(a => a.UpdateJobId == updateJobId)
            .OrderBy(a => a.OccurredAtUtc)
            .ToListAsync(cancellationToken);
}
