namespace GcsAutomation.Application.SubformatResync;

using GcsAutomation.Application.Common.Models;
using GcsAutomation.Domain.Approvals;
using GcsAutomation.Domain.SubformatResync;
using GcsAutomation.Domain.UpdateJobs;

public interface ISubformatResyncRepository
{
    Task<IReadOnlyList<SubformatRecord>> ListForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default);
    Task<SubformatRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddRecordsAsync(IEnumerable<SubformatRecord> records, CancellationToken cancellationToken = default);

    Task<ForceResyncApproval?> GetLatestForceResyncForRecordAsync(
        Guid updateJobId, string moduleName, string regionCode, string recordName, CancellationToken cancellationToken = default);
    Task AddForceResyncApprovalAsync(ForceResyncApproval approval, CancellationToken cancellationToken = default);

    Task<ExecutionAttempt?> GetExecutionAttemptByKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ExecutionAttempt>> ListAttemptsForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default);
    Task AddExecutionAttemptAsync(ExecutionAttempt attempt, CancellationToken cancellationToken = default);
    Task AddWorkflowStepAsync(WorkflowStep step, CancellationToken cancellationToken = default);
}

public interface ISubformatResyncService
{
    Task<Result<SubformatResyncSummaryDto>> GetSummaryAsync(Guid updateJobId, CancellationToken cancellationToken = default);
    Task<Result<SubformatResyncSummaryDto>> InitializeQueueAsync(Guid updateJobId, InitializeSubformatQueueRequest request, CancellationToken cancellationToken = default);
    Task<Result<SubformatRecordDto>> InspectItemAsync(Guid updateJobId, InspectSubformatItemRequest request, CancellationToken cancellationToken = default);
    Task<Result<SubformatRecordDto>> DecideForceResyncAsync(Guid updateJobId, DecideForceResyncRequest request, CancellationToken cancellationToken = default);
    Task<Result<SubformatRecordDto>> RecordImportOutcomeAsync(Guid updateJobId, RecordSubformatImportOutcomeRequest request, CancellationToken cancellationToken = default);
    Task<Result<SubformatResyncSummaryDto>> ContinueCheckpointAsync(Guid updateJobId, ContinueSubformatCheckpointRequest request, CancellationToken cancellationToken = default);
}
