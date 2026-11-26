namespace GcsAutomation.Application.Backups;

using System.Text.Json;
using GcsAutomation.Application.Approvals;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.Common.Models;
using GcsAutomation.Application.PreChecks;
using GcsAutomation.Application.Trackers;
using GcsAutomation.Domain.Backups;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Evidence;
using GcsAutomation.Domain.Trackers;
using GcsAutomation.Domain.UpdateJobs;

public sealed class TemplateBackupService : ITemplateBackupService
{
    private readonly IUpdateJobRepository _jobRepo;
    private readonly IPreCheckRepository _preCheckRepo;
    private readonly IBackupRepository _backupRepo;
    private readonly IDocumentRepository _docRepo;
    private readonly IDocumentStorageService _storage;
    private readonly ITrackerWorkbookService _trackerWorkbook;
    private readonly IWorkflowConfigurationRepository _configRepo;
    private readonly IApprovalService _approvalService;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;
    private readonly IWorkflowNotificationPublisher _notifications;
    private readonly IUnitOfWork _unitOfWork;

    public TemplateBackupService(
        IUpdateJobRepository jobRepo,
        IPreCheckRepository preCheckRepo,
        IBackupRepository backupRepo,
        IDocumentRepository docRepo,
        IDocumentStorageService storage,
        ITrackerWorkbookService trackerWorkbook,
        IWorkflowConfigurationRepository configRepo,
        IApprovalService approvalService,
        ICurrentUserService currentUser,
        IAuditService audit,
        IWorkflowNotificationPublisher notifications,
        IUnitOfWork unitOfWork)
    {
        _jobRepo = jobRepo;
        _preCheckRepo = preCheckRepo;
        _backupRepo = backupRepo;
        _docRepo = docRepo;
        _storage = storage;
        _trackerWorkbook = trackerWorkbook;
        _configRepo = configRepo;
        _approvalService = approvalService;
        _currentUser = currentUser;
        _audit = audit;
        _notifications = notifications;
        _unitOfWork = unitOfWork;
    }

    public async Task<BackupSopPolicy?> GetConfiguredSopPolicyAsync(CancellationToken cancellationToken = default)
    {
        var cfg = await _configRepo.GetByKeyAsync("BackupSopConfig", "DefaultPolicy", cancellationToken);
        if (cfg is null || string.IsNullOrWhiteSpace(cfg.ConfigValueJson))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<BackupSopPolicy>(cfg.ConfigValueJson);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static string FormatBackupDescription(BackupSopPolicy policy, DateTimeOffset utcNow)
    {
        var prefix = string.IsNullOrWhiteSpace(policy.DescriptionPrefix) ? "Old_GHS_" : policy.DescriptionPrefix;
        var dateFmt = string.IsNullOrWhiteSpace(policy.DateFormat) ? "yy/MM/dd" : policy.DateFormat;
        return $"{prefix}{utcNow.ToString(dateFmt)}";
    }

    public async Task<Result<BackupSummaryDto>> GetSummaryAsync(
        Guid updateJobId,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<BackupSummaryDto>.Failure("Update job not found.");
        }

        var regions = await _preCheckRepo.GetRegionDiscoveriesAsync(updateJobId, cancellationToken);
        var applicable = regions
            .Where(r => r.IsIncludedInStandardResync && !r.IsJapan && r.Category == RegionCategory.Geographical)
            .Select(r => r.RegionCodeOrName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var backups = await _backupRepo.ListForJobAsync(updateJobId, cancellationToken);
        var policy = await GetConfiguredSopPolicyAsync(cancellationToken);

        var allVerified = applicable.Count > 0 && applicable.All(reg =>
            backups.Any(b => b.RegionCode.Equals(reg, StringComparison.OrdinalIgnoreCase) && b.IsVerifiedInStudio));

        return Result<BackupSummaryDto>.Success(new BackupSummaryDto(
            updateJobId,
            job.Status.ToString(),
            policy,
            applicable,
            backups.Select(Map).ToList(),
            allVerified));
    }

    public async Task<Result<BackupRecordDto>> RecordBackupOutcomeAsync(
        Guid updateJobId,
        RecordRegionBackupInput input,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<BackupRecordDto>.Failure("Update job not found.");
        }

        if (input.RegionCode.Contains("Japan", StringComparison.OrdinalIgnoreCase))
        {
            return Result<BackupRecordDto>.Failure("Japan is excluded from standard regional backup/resync loops.");
        }

        if (string.IsNullOrWhiteSpace(input.BackupCode) || string.IsNullOrWhiteSpace(input.BackupDescription))
        {
            return Result<BackupRecordDto>.Failure("Backup code and Old_GHS description are required.");
        }

        var actor = GetActor();
        Guid? evidenceId = null;
        if (!string.IsNullOrWhiteSpace(input.EvidenceRelativePath))
        {
            var evidence = new EvidenceFile
            {
                UpdateJobId = updateJobId,
                EvidenceType = "TemplateBackup",
                RegionCode = input.RegionCode.Trim(),
                RelatedRecordName = $"{input.BackupCode}:{input.BackupDescription}",
                FileName = Path.GetFileName(input.EvidenceRelativePath),
                StoredRelativePath = input.EvidenceRelativePath,
                ContentType = "image/png",
                FileSizeBytes = input.EvidenceFileSizeBytes,
                Sha256Hash = input.EvidenceSha256 ?? string.Empty,
                IsSecretMasked = true,
                CreatedBy = actor
            };
            await _backupRepo.AddEvidenceAsync(evidence, cancellationToken);
            evidenceId = evidence.Id;
        }

        var existing = await _backupRepo.GetByJobAndRegionAsync(updateJobId, input.RegionCode.Trim(), cancellationToken);
        if (existing is null)
        {
            existing = new BackupRecord
            {
                UpdateJobId = updateJobId,
                RegionCode = input.RegionCode.Trim(),
                BackupCode = input.BackupCode.Trim(),
                BackupDescription = input.BackupDescription.Trim(),
                SourceTemplateName = input.SourceTemplateName.Trim(),
                IsVerifiedInStudio = input.IsVerifiedInStudio,
                CompletionResult = input.IsVerifiedInStudio ? input.CompletionResult : "NOT_VERIFIED",
                BackedUpAtUtc = input.IsVerifiedInStudio ? DateTimeOffset.UtcNow : null,
                EvidenceFileId = evidenceId,
                CreatedBy = actor
            };
            await _backupRepo.AddBackupAsync(existing, cancellationToken);
        }
        else
        {
            existing.BackupCode = input.BackupCode.Trim();
            existing.BackupDescription = input.BackupDescription.Trim();
            existing.SourceTemplateName = input.SourceTemplateName.Trim();
            existing.IsVerifiedInStudio = input.IsVerifiedInStudio;
            existing.CompletionResult = input.IsVerifiedInStudio ? input.CompletionResult : "NOT_VERIFIED";
            existing.BackedUpAtUtc = input.IsVerifiedInStudio ? DateTimeOffset.UtcNow : null;
            existing.EvidenceFileId = evidenceId ?? existing.EvidenceFileId;
            existing.ModifiedBy = actor;
            existing.ModifiedAtUtc = DateTimeOffset.UtcNow;
        }

        if (input.IsVerifiedInStudio)
        {
            await TryUpdateTrackerBackupCellAsync(updateJobId, existing, actor, cancellationToken);
        }

        if (JobStateMachine.CanTransition(job.Status, JobStatus.PausedBackupConfirmation))
        {
            job.Status = JobStatus.PausedBackupConfirmation;
            job.StatusReason = input.IsVerifiedInStudio
                ? $"Verified backup for {existing.RegionCode}. Awaiting employee confirmation."
                : $"Backup for {existing.RegionCode} was not verified in Studio; employee review required.";
            job.ModifiedBy = actor;
            job.ModifiedAtUtc = DateTimeOffset.UtcNow;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _audit.RecordAsync(
            updateJobId,
            "TemplateBackupRecorded",
            nameof(BackupRecord),
            existing.Id.ToString(),
            $"Backup '{existing.BackupDescription}' for region {existing.RegionCode}: Verified={existing.IsVerifiedInStudio}.",
            cancellationToken: cancellationToken);

        await _notifications.PublishJobUpdateAsync(
            new WorkflowNotificationDto(
                updateJobId,
                job.JobReferenceNumber,
                "TemplateBackupRecorded",
                job.Status.ToString(),
                $"Backup recorded for {existing.RegionCode} (Verified={existing.IsVerifiedInStudio}).",
                true,
                DateTimeOffset.UtcNow),
            cancellationToken);

        return Result<BackupRecordDto>.Success(Map(existing));
    }

    public async Task<Result<BackupSummaryDto>> ConfirmBackupCompletionAsync(
        Guid updateJobId,
        ConfirmBackupsRequest request,
        CancellationToken cancellationToken = default)
    {
        var summaryResult = await GetSummaryAsync(updateJobId, cancellationToken);
        if (!summaryResult.Succeeded)
        {
            return summaryResult;
        }

        if (request.Decision == ApprovalDecision.Approved && !summaryResult.Value!.AllApplicableRegionsVerified)
        {
            return Result<BackupSummaryDto>.Failure(
                "Cannot approve backup completion: one or more applicable regions do not have a Studio-verified backup.");
        }

        var job = (await _jobRepo.GetByIdAsync(updateJobId, cancellationToken))!;
        var approval = await _approvalService.RequestApprovalAsync(
            updateJobId,
            null,
            ApprovalType.BackupCompletion,
            "Old Authoring Template Backup Confirmation",
            "Confirm Old Authoring Template backups before proceeding to Subformat from GCS resync.",
            string.Join(", ", summaryResult.Value!.ApplicableRegions),
            cancellationToken);

        if (approval.Succeeded && request.Decision != ApprovalDecision.Pending)
        {
            await _approvalService.DecideAsync(
                approval.Value!.Id,
                new SubmitApprovalDecisionRequest(request.Decision, request.Remarks),
                cancellationToken);
        }

        var actor = GetActor();
        if (request.Decision == ApprovalDecision.Approved)
        {
            if (JobStateMachine.CanTransition(job.Status, JobStatus.SubformatResyncRunning))
            {
                job.Status = JobStatus.SubformatResyncRunning;
            }
            job.StatusReason = "Template backups confirmed by employee; ready for Subformat from GCS resync.";
        }
        else if (request.Decision == ApprovalDecision.Declined)
        {
            job.Status = JobStatus.Blocked;
            job.StatusReason = string.IsNullOrWhiteSpace(request.Remarks)
                ? "Backup confirmation declined."
                : $"Backup declined: {request.Remarks.Trim()}";
        }
        else
        {
            job.Status = JobStatus.PausedBackupConfirmation;
            job.StatusReason = "Backup workflow paused by employee.";
        }

        job.ModifiedBy = actor;
        job.ModifiedAtUtc = DateTimeOffset.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetSummaryAsync(updateJobId, cancellationToken);
    }

    private async Task TryUpdateTrackerBackupCellAsync(
        Guid updateJobId,
        BackupRecord backup,
        string actor,
        CancellationToken cancellationToken)
    {
        var tracker = await _docRepo.GetLatestTrackerForJobAsync(updateJobId, cancellationToken);
        if (tracker?.WorkingCopyPath is null)
        {
            return;
        }

        var mappingCfg = await _configRepo.GetByKeyAsync("TrackerMappings", "OldAuthoringTemplateBackup", cancellationToken);
        if (mappingCfg is null || string.IsNullOrWhiteSpace(mappingCfg.ConfigValueJson))
        {
            return;
        }

        // Configurable mapping format: {"WorksheetName":"Tracker","RegionColumn":"A","TargetColumn":"D","StatusValue":"Completed"}
        try
        {
            using var doc = JsonDocument.Parse(mappingCfg.ConfigValueJson);
            var root = doc.RootElement;
            var sheetName = root.GetProperty("WorksheetName").GetString();
            var regionCol = root.GetProperty("RegionColumn").GetString();
            var targetCol = root.GetProperty("TargetColumn").GetString();
            var statusValue = root.TryGetProperty("StatusValue", out var sv) ? sv.GetString() ?? "Completed" : "Completed";

            if (string.IsNullOrWhiteSpace(sheetName) || string.IsNullOrWhiteSpace(regionCol) || string.IsNullOrWhiteSpace(targetCol))
            {
                return;
            }

            var updatedCells = await _trackerWorkbook.UpdateRegionRowCellAsync(
                tracker.WorkingCopyPath,
                sheetName,
                regionCol,
                backup.RegionCode,
                targetCol,
                $"{statusValue} ({backup.BackupDescription})",
                cancellationToken);

            foreach (var upd in updatedCells)
            {
                await _backupRepo.AddTrackerUpdateAsync(new TrackerUpdate
                {
                    UpdateJobId = updateJobId,
                    TrackerDocumentId = tracker.Id,
                    WorksheetName = upd.WorksheetName,
                    CellAddress = upd.CellAddress,
                    PreviousValue = upd.PreviousValue,
                    NewValue = upd.NewValue,
                    WorkflowStep = WorkflowStepType.OldAuthoringTemplateBackup,
                    RegionCode = backup.RegionCode,
                    CreatedBy = actor
                }, cancellationToken);
            }
        }
        catch (JsonException)
        {
            // Malformed mapping config does not corrupt tracker.
        }
    }

    private string GetActor() =>
        string.IsNullOrWhiteSpace(_currentUser.UserName) ? "system" : _currentUser.UserName;

    private static BackupRecordDto Map(BackupRecord b) => new(
        b.Id,
        b.RegionCode,
        b.BackupCode,
        b.BackupDescription,
        b.SourceTemplateName,
        b.IsVerifiedInStudio,
        b.CompletionResult,
        b.BackedUpAtUtc,
        b.EvidenceFileId);
}
