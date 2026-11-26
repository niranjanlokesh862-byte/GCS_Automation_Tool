namespace GcsAutomation.Application.RuleGroupResync;

using GcsAutomation.Application.Common.Models;
using GcsAutomation.Domain.RuleGroupResync;

public interface IRuleGroupResyncRepository
{
    Task<IReadOnlyList<RuleGroupRecord>> ListForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default);
    Task<RuleGroupRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddRecordsAsync(IEnumerable<RuleGroupRecord> records, CancellationToken cancellationToken = default);
}

public interface IRuleGroupResyncService
{
    Task<Result<RuleGroupResyncSummaryDto>> GetSummaryAsync(Guid updateJobId, CancellationToken cancellationToken = default);
    Task<Result<RuleGroupResyncSummaryDto>> InitializeQueueAsync(Guid updateJobId, InitializeRuleGroupQueueRequest request, CancellationToken cancellationToken = default);
    Task<Result<RuleGroupRecordDto>> InspectRuleGroupAsync(Guid updateJobId, InspectRuleGroupRequest request, CancellationToken cancellationToken = default);
    Task<Result<RuleGroupRecordDto>> DecideForceResyncAsync(Guid updateJobId, DecideRuleGroupForceResyncRequest request, CancellationToken cancellationToken = default);
    Task<Result<RuleGroupRecordDto>> RecordImportOutcomeAsync(Guid updateJobId, RecordRuleGroupImportOutcomeRequest request, CancellationToken cancellationToken = default);
    Task<Result<RuleGroupResyncSummaryDto>> ContinueAfterRegionAsync(Guid updateJobId, ContinueRuleGroupRegionRequest request, CancellationToken cancellationToken = default);
}
