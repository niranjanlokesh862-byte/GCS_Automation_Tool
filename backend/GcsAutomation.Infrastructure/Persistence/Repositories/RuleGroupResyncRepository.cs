namespace GcsAutomation.Infrastructure.Persistence.Repositories;

using GcsAutomation.Application.RuleGroupResync;
using GcsAutomation.Domain.RuleGroupResync;
using Microsoft.EntityFrameworkCore;

public sealed class RuleGroupResyncRepository : IRuleGroupResyncRepository
{
    private readonly GcsDbContext _db;

    public RuleGroupResyncRepository(GcsDbContext db) => _db = db;

    public async Task<IReadOnlyList<RuleGroupRecord>> ListForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
        await _db.RuleGroupRecords
            .Where(r => r.UpdateJobId == updateJobId)
            .OrderBy(r => r.ExecutionOrder)
            .ToListAsync(cancellationToken);

    public Task<RuleGroupRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.RuleGroupRecords.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task AddRecordsAsync(IEnumerable<RuleGroupRecord> records, CancellationToken cancellationToken = default) =>
        _db.RuleGroupRecords.AddRangeAsync(records, cancellationToken);
}
