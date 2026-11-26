namespace GcsAutomation.Infrastructure.Persistence.Repositories;

using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Domain.Approvals;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Customers;
using GcsAutomation.Domain.UpdateJobs;
using Microsoft.EntityFrameworkCore;

public sealed class UpdateJobRepository : IUpdateJobRepository
{
    private static readonly JobStatus[] TerminalStatuses =
    [
        JobStatus.Completed,
        JobStatus.Cancelled,
        JobStatus.Failed
    ];

    private readonly GcsDbContext _db;
    public UpdateJobRepository(GcsDbContext db) => _db = db;

    public Task<UpdateJob?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.UpdateJobs
            .Include(j => j.Customer)
            .Include(j => j.CustomerEnvironment)
            .FirstOrDefaultAsync(j => j.Id == id, cancellationToken);

    public async Task<IReadOnlyList<UpdateJob>> ListRecentAsync(int take, CancellationToken cancellationToken = default) =>
        await _db.UpdateJobs
            .AsNoTracking()
            .Include(j => j.Customer)
            .OrderByDescending(j => j.CreatedAtUtc)
            .Take(Math.Clamp(take, 1, 200))
            .ToListAsync(cancellationToken);

    public Task<bool> HasActiveJobForEnvironmentAsync(Guid customerEnvironmentId, CancellationToken cancellationToken = default) =>
        _db.UpdateJobs.AnyAsync(
            j => j.CustomerEnvironmentId == customerEnvironmentId && !TerminalStatuses.Contains(j.Status),
            cancellationToken);

    public Task AddAsync(UpdateJob job, CancellationToken cancellationToken = default) =>
        _db.UpdateJobs.AddAsync(job, cancellationToken).AsTask();
}

public sealed class CustomerRepository : ICustomerRepository
{
    private readonly GcsDbContext _db;
    public CustomerRepository(GcsDbContext db) => _db = db;

    public Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Customers.Include(c => c.Environments).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<Customer?> GetByCodeAsync(string customerCode, CancellationToken cancellationToken = default) =>
        _db.Customers.Include(c => c.Environments).FirstOrDefaultAsync(c => c.CustomerCode == customerCode, cancellationToken);

    public Task<CustomerEnvironment?> GetEnvironmentByIdAsync(Guid environmentId, CancellationToken cancellationToken = default) =>
        _db.CustomerEnvironments.FirstOrDefaultAsync(e => e.Id == environmentId, cancellationToken);

    public async Task<IReadOnlyList<Customer>> ListAsync(CancellationToken cancellationToken = default) =>
        await _db.Customers.AsNoTracking().Include(c => c.Environments).OrderBy(c => c.Name).ToListAsync(cancellationToken);

    public Task AddCustomerAsync(Customer customer, CancellationToken cancellationToken = default) =>
        _db.Customers.AddAsync(customer, cancellationToken).AsTask();

    public Task AddEnvironmentAsync(CustomerEnvironment environment, CancellationToken cancellationToken = default) =>
        _db.CustomerEnvironments.AddAsync(environment, cancellationToken).AsTask();
}

public sealed class UserRepository : IUserRepository
{
    private readonly GcsDbContext _db;
    public UserRepository(GcsDbContext db) => _db = db;

    public Task<User?> GetByExternalIdentityAsync(string externalIdentityId, CancellationToken cancellationToken = default) =>
        _db.Users.FirstOrDefaultAsync(u => u.ExternalIdentityId == externalIdentityId, cancellationToken);

    public Task AddAsync(User user, CancellationToken cancellationToken = default) =>
        _db.Users.AddAsync(user, cancellationToken).AsTask();
}

public sealed class ApprovalRepository : IApprovalRepository
{
    private readonly GcsDbContext _db;
    public ApprovalRepository(GcsDbContext db) => _db = db;

    public Task<WorkflowApproval?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.WorkflowApprovals.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public async Task<IReadOnlyList<WorkflowApproval>> ListPendingForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
        await _db.WorkflowApprovals
            .AsNoTracking()
            .Where(a => a.UpdateJobId == updateJobId && a.Decision == ApprovalDecision.Pending)
            .OrderBy(a => a.RequestedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<WorkflowApproval>> ListAllPendingAsync(CancellationToken cancellationToken = default) =>
        await _db.WorkflowApprovals
            .AsNoTracking()
            .Where(a => a.Decision == ApprovalDecision.Pending)
            .OrderBy(a => a.RequestedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<WorkflowApproval>> ListHistoryAsync(Guid? updateJobId = null, CancellationToken cancellationToken = default)
    {
        var query = _db.WorkflowApprovals.AsNoTracking();
        if (updateJobId.HasValue)
        {
            query = query.Where(a => a.UpdateJobId == updateJobId.Value);
        }
        return await query.OrderByDescending(a => a.RequestedAtUtc).Take(200).ToListAsync(cancellationToken);
    }

    public Task AddAsync(WorkflowApproval approval, CancellationToken cancellationToken = default) =>
        _db.WorkflowApprovals.AddAsync(approval, cancellationToken).AsTask();
}

public sealed class WorkflowConfigurationRepository : IWorkflowConfigurationRepository
{
    private readonly GcsDbContext _db;
    public WorkflowConfigurationRepository(GcsDbContext db) => _db = db;

    public async Task<IReadOnlyList<WorkflowConfiguration>> ListActiveAsync(
        string? category = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.WorkflowConfigurations.AsNoTracking().Where(c => c.IsActive);
        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(c => c.Category == category);
        }
        return await query.OrderBy(c => c.Category).ThenBy(c => c.ConfigKey).ToListAsync(cancellationToken);
    }

    public Task<WorkflowConfiguration?> GetByKeyAsync(
        string category,
        string configKey,
        CancellationToken cancellationToken = default) =>
        _db.WorkflowConfigurations.FirstOrDefaultAsync(
            c => c.Category == category && c.ConfigKey == configKey,
            cancellationToken);

    public async Task UpsertAsync(WorkflowConfiguration configuration, CancellationToken cancellationToken = default)
    {
        var existing = await GetByKeyAsync(configuration.Category, configuration.ConfigKey, cancellationToken);
        if (existing is null)
        {
            await _db.WorkflowConfigurations.AddAsync(configuration, cancellationToken);
        }
        else
        {
            existing.ConfigValueJson = configuration.ConfigValueJson;
            existing.Description = configuration.Description;
            existing.IsActive = configuration.IsActive;
            existing.ModifiedAtUtc = DateTimeOffset.UtcNow;
            existing.ModifiedBy = configuration.ModifiedBy;
        }
    }
}
