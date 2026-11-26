namespace GcsAutomation.Infrastructure.Persistence.Repositories;

using GcsAutomation.Application.SubformatResync;
using GcsAutomation.Domain.Approvals;
using GcsAutomation.Domain.SubformatResync;
using GcsAutomation.Domain.UpdateJobs;
using Microsoft.EntityFrameworkCore;

public sealed class SubformatResyncRepository : ISubformatResyncRepository
{
    private readonly GcsDbContext _db;

    public SubformatResyncRepository(GcsDbContext db) => _db = db;

    public async Task<IReadOnlyList<SubformatRecord>> ListForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
        await _db.SubformatRecords
            .Where(r => r.UpdateJobId == updateJobId)
            .OrderBy(r => r.RegionCode)
            .ThenBy(r => r.ExecutionOrder)
            .ToListAsync(cancellationToken);

    public Task<SubformatRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.SubformatRecords.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public Task AddRecordsAsync(IEnumerable<SubformatRecord> records, CancellationToken cancellationToken = default) =>
        _db.SubformatRecords.AddRangeAsync(records, cancellationToken);

    public Task<ForceResyncApproval?> GetLatestForceResyncForRecordAsync(
        Guid updateJobId, string moduleName, string regionCode, string recordName, CancellationToken cancellationToken = default) =>
        _db.ForceResyncApprovals
            .Where(f => f.UpdateJobId == updateJobId && f.ModuleName == moduleName && f.RegionCode == regionCode && f.RecordName == recordName)
            .OrderByDescending(f => f.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    public Task AddForceResyncApprovalAsync(ForceResyncApproval approval, CancellationToken cancellationToken = default) =>
        _db.ForceResyncApprovals.AddAsync(approval, cancellationToken).AsTask();

    public Task<ExecutionAttempt?> GetExecutionAttemptByKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default) =>
        _db.ExecutionAttempts.FirstOrDefaultAsync(a => a.IdempotencyKey == idempotencyKey, cancellationToken);

    public async Task<IReadOnlyList<ExecutionAttempt>> ListAttemptsForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
        await _db.ExecutionAttempts.AsNoTracking()
            .Where(a => a.UpdateJobId == updateJobId)
            .OrderByDescending(a => a.StartedAtUtc)
            .ToListAsync(cancellationToken);

    public Task AddExecutionAttemptAsync(ExecutionAttempt attempt, CancellationToken cancellationToken = default) =>
        _db.ExecutionAttempts.AddAsync(attempt, cancellationToken).AsTask();

    public Task AddWorkflowStepAsync(WorkflowStep step, CancellationToken cancellationToken = default) =>
        _db.WorkflowSteps.AddAsync(step, cancellationToken).AsTask();
}
