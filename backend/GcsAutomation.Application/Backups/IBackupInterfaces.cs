namespace GcsAutomation.Application.Backups;

using GcsAutomation.Application.Common.Models;
using GcsAutomation.Domain.Backups;
using GcsAutomation.Domain.Evidence;
using GcsAutomation.Domain.Trackers;

public interface IBackupRepository
{
    Task<IReadOnlyList<BackupRecord>> ListForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default);
    Task<BackupRecord?> GetByJobAndRegionAsync(Guid updateJobId, string regionCode, CancellationToken cancellationToken = default);
    Task AddBackupAsync(BackupRecord record, CancellationToken cancellationToken = default);
    Task AddEvidenceAsync(EvidenceFile evidence, CancellationToken cancellationToken = default);
    Task AddTrackerUpdateAsync(TrackerUpdate update, CancellationToken cancellationToken = default);
}

public interface ITemplateBackupService
{
    Task<Result<BackupSummaryDto>> GetSummaryAsync(Guid updateJobId, CancellationToken cancellationToken = default);
    Task<Result<BackupRecordDto>> RecordBackupOutcomeAsync(Guid updateJobId, RecordRegionBackupInput input, CancellationToken cancellationToken = default);
    Task<Result<BackupSummaryDto>> ConfirmBackupCompletionAsync(Guid updateJobId, ConfirmBackupsRequest request, CancellationToken cancellationToken = default);
    Task<BackupSopPolicy?> GetConfiguredSopPolicyAsync(CancellationToken cancellationToken = default);
}
