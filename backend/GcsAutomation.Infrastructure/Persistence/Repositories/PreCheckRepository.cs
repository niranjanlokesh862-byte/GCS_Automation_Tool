namespace GcsAutomation.Infrastructure.Persistence.Repositories;

using GcsAutomation.Application.PreChecks;
using GcsAutomation.Domain.PreChecks;
using GcsAutomation.Domain.Regions;
using Microsoft.EntityFrameworkCore;

public sealed class PreCheckRepository : IPreCheckRepository
{
    private readonly GcsDbContext _db;

    public PreCheckRepository(GcsDbContext db) => _db = db;

    public async Task ReplacePreCheckDataAsync(
        Guid updateJobId,
        StudioVersionCheck versionCheck,
        ChemAdvisorCheck chemAdvisorCheck,
        IEnumerable<RegionDiscovery> regions,
        IEnumerable<PreCheckResult> results,
        CancellationToken cancellationToken = default)
    {
        var oldVersions = await _db.StudioVersionChecks.Where(x => x.UpdateJobId == updateJobId).ToListAsync(cancellationToken);
        var oldChem = await _db.ChemAdvisorChecks.Where(x => x.UpdateJobId == updateJobId).ToListAsync(cancellationToken);
        var oldRegions = await _db.RegionDiscoveries.Where(x => x.UpdateJobId == updateJobId).ToListAsync(cancellationToken);
        var oldResults = await _db.PreCheckResults.Where(x => x.UpdateJobId == updateJobId).ToListAsync(cancellationToken);

        _db.StudioVersionChecks.RemoveRange(oldVersions);
        _db.ChemAdvisorChecks.RemoveRange(oldChem);
        _db.RegionDiscoveries.RemoveRange(oldRegions);
        _db.PreCheckResults.RemoveRange(oldResults);

        await _db.StudioVersionChecks.AddAsync(versionCheck, cancellationToken);
        await _db.ChemAdvisorChecks.AddAsync(chemAdvisorCheck, cancellationToken);
        await _db.RegionDiscoveries.AddRangeAsync(regions, cancellationToken);
        await _db.PreCheckResults.AddRangeAsync(results, cancellationToken);
    }

    public Task<StudioVersionCheck?> GetLatestVersionCheckAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
        _db.StudioVersionChecks.AsNoTracking()
            .Where(x => x.UpdateJobId == updateJobId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<ChemAdvisorCheck?> GetLatestChemAdvisorCheckAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
        _db.ChemAdvisorChecks.AsNoTracking()
            .Where(x => x.UpdateJobId == updateJobId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<RegionDiscovery>> GetRegionDiscoveriesAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
        await _db.RegionDiscoveries
            .Where(x => x.UpdateJobId == updateJobId)
            .OrderBy(x => x.SourceScreen)
            .ThenBy(x => x.RegionCodeOrName)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PreCheckResult>> GetPreCheckResultsAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
        await _db.PreCheckResults.AsNoTracking()
            .Where(x => x.UpdateJobId == updateJobId)
            .OrderBy(x => x.CheckCategory)
            .ThenBy(x => x.CheckName)
            .ToListAsync(cancellationToken);
}
