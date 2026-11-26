namespace GcsAutomation.Application.Common.Interfaces;

using GcsAutomation.Application.Common.Models;
using GcsAutomation.Domain.Approvals;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Customers;
using GcsAutomation.Domain.UpdateJobs;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface ICurrentUserService
{
    string IdentityId { get; }
    string UserName { get; }
    IReadOnlyCollection<string> Roles { get; }
    bool IsAuthenticated { get; }
}

public interface ISecretRedactor
{
    string Redact(string? input);
}

public sealed record VolatileStudioCredential(
    string Username,
    string Password,
    DateTimeOffset ExpiresAtUtc);

public interface IVolatileCredentialStore
{
    void Store(Guid updateJobId, string username, string password, TimeSpan lifetime);
    VolatileStudioCredential? Retrieve(Guid updateJobId);
    void Clear(Guid updateJobId);
}

public interface IAuditService
{
    Task RecordAsync(
        Guid? updateJobId,
        string eventType,
        string entityName,
        string? entityId,
        string summary,
        string? metadataJson = null,
        CancellationToken cancellationToken = default);
}

public interface IWorkflowNotificationPublisher
{
    Task PublishJobUpdateAsync(WorkflowNotificationDto notification, CancellationToken cancellationToken = default);
}

public interface IUpdateJobRepository
{
    Task<UpdateJob?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UpdateJob>> ListRecentAsync(int take, CancellationToken cancellationToken = default);
    Task<bool> HasActiveJobForEnvironmentAsync(Guid customerEnvironmentId, CancellationToken cancellationToken = default);
    Task AddAsync(UpdateJob job, CancellationToken cancellationToken = default);
}

public interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Customer?> GetByCodeAsync(string customerCode, CancellationToken cancellationToken = default);
    Task<CustomerEnvironment?> GetEnvironmentByIdAsync(Guid environmentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Customer>> ListAsync(CancellationToken cancellationToken = default);
    Task AddCustomerAsync(Customer customer, CancellationToken cancellationToken = default);
    Task AddEnvironmentAsync(CustomerEnvironment environment, CancellationToken cancellationToken = default);
}

public interface IUserRepository
{
    Task<User?> GetByExternalIdentityAsync(string externalIdentityId, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
}

public interface IApprovalRepository
{
    Task<WorkflowApproval?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WorkflowApproval>> ListPendingForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WorkflowApproval>> ListAllPendingAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WorkflowApproval>> ListHistoryAsync(Guid? updateJobId = null, CancellationToken cancellationToken = default);
    Task AddAsync(WorkflowApproval approval, CancellationToken cancellationToken = default);
}

public interface IWorkflowConfigurationRepository
{
    Task<IReadOnlyList<WorkflowConfiguration>> ListActiveAsync(string? category = null, CancellationToken cancellationToken = default);
    Task<WorkflowConfiguration?> GetByKeyAsync(string category, string configKey, CancellationToken cancellationToken = default);
    Task UpsertAsync(WorkflowConfiguration configuration, CancellationToken cancellationToken = default);
}
