namespace GcsAutomation.Infrastructure.Persistence.Repositories;

using GcsAutomation.Application.Backups;
using GcsAutomation.Domain.Backups;
using GcsAutomation.Domain.Evidence;
using GcsAutomation.Domain.Trackers;
using Microsoft.EntityFrameworkCore;

public sealed class BackupRepository : IBackupRepository
{
    private readonly GcsDbContext _db;

    public BackupRepository(GcsDbContext db) => _db = db;

    public async Task<IReadOnlyList<BackupRecord>> ListForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
        await _db.BackupRecords
            .AsNoTracking()
            .Where(b => b.UpdateJobId == updateJobId)
            .OrderBy(b => b.RegionCode)
            .ToListAsync(cancellationToken);

    public Task<BackupRecord?> GetByJobAndRegionAsync(Guid updateJobId, string regionCode, CancellationToken cancellationToken = default) =>
        _db.BackupRecords
            .FirstOrDefaultAsync(b => b.UpdateJobId == updateJobId && b.RegionCode == regionCode, cancellationToken);

    public Task AddBackupAsync(BackupRecord record, CancellationToken cancellationToken = default) =>
        _db.BackupRecords.AddAsync(record, cancellationToken).AsTask();

    public Task AddEvidenceAsync(EvidenceFile evidence, CancellationToken cancellationToken = default) =>
        _db.EvidenceFiles.AddAsync(evidence, cancellationToken).AsTask();

    public Task AddTrackerUpdateAsync(TrackerUpdate update, CancellationToken cancellationToken = default) =>
        _db.TrackerUpdates.AddAsync(update, cancellationToken).AsTask();
}
