namespace GcsAutomation.Application.SubformatResync;

using System.Text.Json;
using GcsAutomation.Application.Approvals;
using GcsAutomation.Application.Backups;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.Common.Models;
using GcsAutomation.Application.PreChecks;
using GcsAutomation.Application.Trackers;
using GcsAutomation.Domain.Approvals;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Evidence;
using GcsAutomation.Domain.SubformatResync;
using GcsAutomation.Domain.Trackers;
using GcsAutomation.Domain.UpdateJobs;

public sealed class SubformatResyncService : ISubformatResyncService
{
    private static readonly SubformatItemType[] StandardItemOrder =
    [
        SubformatItemType.Supplement,
        SubformatItemType.Reference,
        SubformatItemType.Labels,
        SubformatItemType.ReservedData
    ];

    private readonly IUpdateJobRepository _jobRepo;
    private readonly IPreCheckRepository _preCheckRepo;
    private readonly ISubformatResyncRepository _subformatRepo;
    private readonly IBackupRepository _backupRepo;
    private readonly IDocumentRepository _docRepo;
    private readonly ITrackerWorkbookService _trackerWorkbook;
    private readonly IWorkflowConfigurationRepository _configRepo;
    private readonly IApprovalService _approvalService;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;
    private readonly IWorkflowNotificationPublisher _notifications;
    private readonly IUnitOfWork _unitOfWork;

    public SubformatResyncService(
        IUpdateJobRepository jobRepo,
        IPreCheckRepository preCheckRepo,
        ISubformatResyncRepository subformatRepo,
        IBackupRepository backupRepo,
        IDocumentRepository docRepo,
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
        _subformatRepo = subformatRepo;
        _backupRepo = backupRepo;
        _docRepo = docRepo;
        _trackerWorkbook = trackerWorkbook;
        _configRepo = configRepo;
        _approvalService = approvalService;
        _currentUser = currentUser;
        _audit = audit;
        _notifications = notifications;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<SubformatResyncSummaryDto>> GetSummaryAsync(
        Guid updateJobId,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<SubformatResyncSummaryDto>.Failure("Update job not found.");
        }

        var regions = await GetOrderedStandardRegionsAsync(updateJobId, cancellationToken);
        var records = await _subformatRepo.ListForJobAsync(updateJobId, cancellationToken);

        var standardRecords = records.Where(r => !r.IsDeferredForRuleGroup && !r.IsJapanExcluded).ToList();
        var deferredPcn = records.Where(r => r.IsDeferredForRuleGroup).ToList();

        var activeRegion = regions.FirstOrDefault(reg =>
            standardRecords.Where(r => r.RegionCode.Equals(reg, StringComparison.OrdinalIgnoreCase))
                .Any(r => r.StepStatus is not WorkflowStepStatus.Completed and not WorkflowStepStatus.Skipped));

        var allCompleted = regions.Count > 0 && standardRecords.Count > 0 && standardRecords.All(r =>
            r.StepStatus is WorkflowStepStatus.Completed or WorkflowStepStatus.Skipped);

        return Result<SubformatResyncSummaryDto>.Success(new SubformatResyncSummaryDto(
            updateJobId,
            job.Status.ToString(),
            regions,
            activeRegion,
            standardRecords.Select(Map).ToList(),
            deferredPcn.Select(Map).ToList(),
            allCompleted));
    }

    public async Task<Result<SubformatResyncSummaryDto>> InitializeQueueAsync(
        Guid updateJobId,
        InitializeSubformatQueueRequest request,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<SubformatResyncSummaryDto>.Failure("Update job not found.");
        }

        var existing = await _subformatRepo.ListForJobAsync(updateJobId, cancellationToken);
        if (existing.Count > 0)
        {
            return await GetSummaryAsync(updateJobId, cancellationToken);
        }

        var standardRegions = await GetOrderedStandardRegionsAsync(updateJobId, cancellationToken);
        if (standardRegions.Count == 0)
        {
            return Result<SubformatResyncSummaryDto>.Failure("No standard non-Japan geographical regions were confirmed in Pre-Check.");
        }

        var actor = GetActor();
        var toCreate = new List<SubformatRecord>();

        foreach (var region in standardRegions)
        {
            for (var i = 0; i < StandardItemOrder.Length; i++)
            {
                var itemType = StandardItemOrder[i];
                toCreate.Add(new SubformatRecord
                {
                    UpdateJobId = updateJobId,
                    RegionCode = region,
                    ItemType = itemType,
                    ItemDescription = itemType.ToString(),
                    ExecutionOrder = i + 1,
                    IsPresentInStudio = true,
                    IsDeferredForRuleGroup = false,
                    IsJapanExcluded = false,
                    StepStatus = WorkflowStepStatus.Pending,
                    CreatedBy = actor
                });
            }
        }

        var preCheckRegions = await _preCheckRepo.GetRegionDiscoveriesAsync(updateJobId, cancellationToken);
        var pcnNames = (request.ObservedPcnSubformats ?? [])
            .Concat(preCheckRegions.Where(r => r.Category == RegionCategory.Pcn).Select(r => r.RegionCodeOrName))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var pcnOrder = 1;
        foreach (var pcnName in pcnNames)
        {
            toCreate.Add(new SubformatRecord
            {
                UpdateJobId = updateJobId,
                RegionCode = "PCN",
                ItemType = SubformatItemType.PcnSubformat,
                ItemDescription = pcnName,
                ExecutionOrder = pcnOrder++,
                IsDeferredForRuleGroup = true,
                StepStatus = WorkflowStepStatus.Deferred,
                CreatedBy = actor
            });
        }

        await _subformatRepo.AddRecordsAsync(toCreate, cancellationToken);
        if (JobStateMachine.CanTransition(job.Status, JobStatus.SubformatResyncRunning))
        {
            job.Status = JobStatus.SubformatResyncRunning;
        }
        job.StatusReason = $"Initialized Subformat resync for {standardRegions.Count} non-Japan region(s). PCN deferred: {pcnNames.Count}.";
        job.ModifiedBy = actor;
        job.ModifiedAtUtc = DateTimeOffset.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _audit.RecordAsync(
            updateJobId,
            "SubformatQueueInitialized",
            nameof(SubformatRecord),
            updateJobId.ToString(),
            $"Initialized {standardRegions.Count} standard region(s); deferred {pcnNames.Count} PCN item(s) until after Rule Group resync.",
            cancellationToken: cancellationToken);

        return await GetSummaryAsync(updateJobId, cancellationToken);
    }

    public async Task<Result<SubformatRecordDto>> InspectItemAsync(
        Guid updateJobId,
        InspectSubformatItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<SubformatRecordDto>.Failure("Update job not found.");
        }

        if (request.RegionCode.Contains("Japan", StringComparison.OrdinalIgnoreCase))
        {
            return Result<SubformatRecordDto>.Failure("Japan is strictly excluded from standard Subformat resync.");
        }

        var records = await _subformatRepo.ListForJobAsync(updateJobId, cancellationToken);
        var record = records.FirstOrDefault(r =>
            r.RegionCode.Equals(request.RegionCode.Trim(), StringComparison.OrdinalIgnoreCase)
            && r.ItemType == request.ItemType
            && !r.IsDeferredForRuleGroup);

        if (record is null)
        {
            return Result<SubformatRecordDto>.Failure($"Subformat record for {request.RegionCode} / {request.ItemType} not found.");
        }

        // Enforce sequential ordering within region
        var priorIncomplete = records.Any(r =>
            r.RegionCode.Equals(record.RegionCode, StringComparison.OrdinalIgnoreCase)
            && !r.IsDeferredForRuleGroup
            && r.ExecutionOrder < record.ExecutionOrder
            && r.StepStatus is not WorkflowStepStatus.Completed and not WorkflowStepStatus.Skipped);

        if (priorIncomplete)
        {
            return Result<SubformatRecordDto>.Failure(
                $"Cannot process {record.ItemType} in {record.RegionCode} before prior items in standard order complete.");
        }

        var actor = GetActor();
        record.ItemDescription = string.IsNullOrWhiteSpace(request.ItemDescription) ? record.ItemType.ToString() : request.ItemDescription.Trim();
        record.IsPresentInStudio = request.IsPresentInStudio;
        record.InitialAction = request.ObservedAction?.Trim();
        record.ModifiedBy = actor;
        record.ModifiedAtUtc = DateTimeOffset.UtcNow;

        if (!request.IsPresentInStudio)
        {
            record.StepStatus = WorkflowStepStatus.WaitingApproval;
            job.Status = JobStatus.PausedItemConfirmation;
            var absentMessage = $"{record.RegionCode} does not contain {GetDisplayItemName(record.ItemType)}.";
            job.StatusReason = absentMessage;

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _approvalService.RequestApprovalAsync(
                updateJobId,
                null,
                ApprovalType.ItemCompletionContinuation,
                $"{record.RegionCode} — {GetDisplayItemName(record.ItemType)} Absent",
                absentMessage,
                $"{record.RegionCode}:{record.ItemType}",
                cancellationToken);

            await PublishAsync(job, "SubformatItemAbsent", absentMessage, true, cancellationToken);
            return Result<SubformatRecordDto>.Success(Map(record));
        }

        if (string.Equals(request.ObservedAction?.Trim(), "No Change", StringComparison.OrdinalIgnoreCase))
        {
            record.StepStatus = WorkflowStepStatus.WaitingApproval;
            job.Status = JobStatus.PausedForceResyncApproval;
            const string prompt = "This item is currently showing No Change. Do you want to proceed with Force Resync?";
            job.StatusReason = prompt;

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            var approval = await _approvalService.RequestApprovalAsync(
                updateJobId,
                null,
                ApprovalType.ForceResync,
                $"Force Resync Approval — {record.RegionCode} {GetDisplayItemName(record.ItemType)}",
                prompt,
                $"{record.RegionCode}:{record.ItemDescription}",
                cancellationToken);

            if (approval.Succeeded)
            {
                await _subformatRepo.AddForceResyncApprovalAsync(new ForceResyncApproval
                {
                    UpdateJobId = updateJobId,
                    WorkflowApprovalId = approval.Value!.Id,
                    ModuleName = "Subformat",
                    RegionCode = record.RegionCode,
                    RecordName = record.ItemDescription,
                    ObservedActionBefore = "No Change",
                    Decision = ApprovalDecision.Pending,
                    CreatedBy = actor
                }, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            await PublishAsync(job, "ForceResyncRequired", prompt, true, cancellationToken);
            return Result<SubformatRecordDto>.Success(Map(record));
        }

        record.StepStatus = WorkflowStepStatus.InProgress;
        job.Status = JobStatus.SubformatResyncRunning;
        job.StatusReason = $"Ready to import {record.RegionCode} {GetDisplayItemName(record.ItemType)} (Action={record.InitialAction}).";
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<SubformatRecordDto>.Success(Map(record));
    }

    public async Task<Result<SubformatRecordDto>> DecideForceResyncAsync(
        Guid updateJobId,
        DecideForceResyncRequest request,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        var record = await _subformatRepo.GetByIdAsync(request.SubformatRecordId, cancellationToken);
        if (job is null || record is null || record.UpdateJobId != updateJobId)
        {
            return Result<SubformatRecordDto>.Failure("Subformat record not found.");
        }

        if (request.Decision == ApprovalDecision.Pending)
        {
            return Result<SubformatRecordDto>.Failure("Explicit decision (Approved, Declined, or Paused) is required.");
        }

        var pending = await _approvalService.ListPendingAsync(updateJobId, cancellationToken);
        var matchingApproval = pending.FirstOrDefault(a =>
            a.ApprovalType == ApprovalType.ForceResync &&
            (a.RelatedStudioRecord?.Contains(record.RegionCode, StringComparison.OrdinalIgnoreCase) ?? false));

        if (matchingApproval is not null)
        {
            await _approvalService.DecideAsync(
                matchingApproval.Id,
                new SubmitApprovalDecisionRequest(request.Decision, request.Remarks),
                cancellationToken);
        }

        var forceRecord = await _subformatRepo.GetLatestForceResyncForRecordAsync(
            updateJobId, "Subformat", record.RegionCode, record.ItemDescription, cancellationToken);
        if (forceRecord is not null)
        {
            forceRecord.Decision = request.Decision;
            forceRecord.ModifiedBy = GetActor();
            forceRecord.ModifiedAtUtc = DateTimeOffset.UtcNow;
        }

        if (request.Decision == ApprovalDecision.Approved)
        {
            record.StepStatus = WorkflowStepStatus.InProgress;
            job.Status = JobStatus.SubformatResyncRunning;
            job.StatusReason = $"Force Resync approved for {record.RegionCode} {GetDisplayItemName(record.ItemType)}.";
        }
        else if (request.Decision == ApprovalDecision.Declined)
        {
            record.StepStatus = WorkflowStepStatus.Skipped;
            job.Status = JobStatus.PausedItemConfirmation;
            job.StatusReason = $"Force Resync declined for {record.RegionCode} {GetDisplayItemName(record.ItemType)}; record left unaltered.";
        }
        else
        {
            record.StepStatus = WorkflowStepStatus.WaitingApproval;
            job.Status = JobStatus.PausedForceResyncApproval;
            job.StatusReason = "Force Resync paused by employee.";
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _audit.RecordAsync(
            updateJobId,
            "SubformatForceResyncDecided",
            nameof(SubformatRecord),
            record.Id.ToString(),
            $"Force Resync for {record.RegionCode}/{record.ItemType} decided as {request.Decision}.",
            cancellationToken: cancellationToken);

        return Result<SubformatRecordDto>.Success(Map(record));
    }

    public async Task<Result<SubformatRecordDto>> RecordImportOutcomeAsync(
        Guid updateJobId,
        RecordSubformatImportOutcomeRequest request,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        var record = await _subformatRepo.GetByIdAsync(request.SubformatRecordId, cancellationToken);
        if (job is null || record is null || record.UpdateJobId != updateJobId)
        {
            return Result<SubformatRecordDto>.Failure("Subformat record not found.");
        }

        // Never Force Resync or mutate if InitialAction was No Change without explicit ForceResyncApproval
        if (string.Equals(record.InitialAction, "No Change", StringComparison.OrdinalIgnoreCase))
        {
            var forceApproval = await _subformatRepo.GetLatestForceResyncForRecordAsync(
                updateJobId, "Subformat", record.RegionCode, record.ItemDescription, cancellationToken);
            if (forceApproval is null || forceApproval.Decision != ApprovalDecision.Approved)
            {
                return Result<SubformatRecordDto>.Failure("Force Resync was not explicitly approved by an employee.");
            }

            if (!string.Equals(request.ActionAfterForceResync?.Trim(), "Import", StringComparison.OrdinalIgnoreCase))
            {
                return Result<SubformatRecordDto>.Failure("Cannot proceed: Action after Force Resync must be confirmed as 'Import'.");
            }
            forceApproval.ObservedActionAfter = request.ActionAfterForceResync;
            forceApproval.ExecutedAtUtc = DateTimeOffset.UtcNow;
        }

        var idempotencyKey = $"{updateJobId:N}:Subformat:{record.RegionCode}:{record.ItemType}:Complete";
        var existingAttempt = await _subformatRepo.GetExecutionAttemptByKeyAsync(idempotencyKey, cancellationToken);
        if (existingAttempt is not null && existingAttempt.Status == "Completed")
        {
            return Result<SubformatRecordDto>.Failure("Duplicate import prevented: this Subformat item is already verified complete.");
        }

        var actor = GetActor();
        var step = new WorkflowStep
        {
            UpdateJobId = updateJobId,
            StepType = WorkflowStepType.SubformatResync,
            StepName = $"{record.RegionCode} - {record.ItemType}",
            SequenceOrder = record.ExecutionOrder,
            RegionCode = record.RegionCode,
            Status = request.IsDisconnectedOrInterrupted ? WorkflowStepStatus.Blocked : WorkflowStepStatus.InProgress,
            StartedAtUtc = DateTimeOffset.UtcNow,
            CreatedBy = actor
        };
        await _subformatRepo.AddWorkflowStepAsync(step, cancellationToken);

        if (request.IsDisconnectedOrInterrupted)
        {
            await _subformatRepo.AddExecutionAttemptAsync(new ExecutionAttempt
            {
                UpdateJobId = updateJobId,
                WorkflowStepId = step.Id,
                IdempotencyKey = $"{idempotencyKey}:{Guid.NewGuid():N}",
                AttemptNumber = 1,
                OperationName = "SubformatImport",
                TargetRecordKey = $"{record.RegionCode}:{record.ItemType}",
                Status = "RequiresReconciliation",
                RequiresReconciliation = true,
                ErrorDetails = request.ErrorDetails ?? "Browser disconnected during import. Reconcile Studio state before resuming.",
                FinishedAtUtc = DateTimeOffset.UtcNow,
                CreatedBy = actor
            }, cancellationToken);

            record.StepStatus = WorkflowStepStatus.Blocked;
            job.Status = JobStatus.Blocked;
            job.StatusReason = "Browser disconnected during Subformat import. Reconcile actual Studio state before resuming.";
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<SubformatRecordDto>.Failure(job.StatusReason);
        }

        // Verify both ImportStatus == Complete AND FinalAction == No Change
        var verifiedComplete =
            string.Equals(request.ImportStatus?.Trim(), "Complete", StringComparison.OrdinalIgnoreCase) &&
            string.Equals(request.FinalAction?.Trim(), "No Change", StringComparison.OrdinalIgnoreCase);

        record.ActionAfterForceResync = request.ActionAfterForceResync;
        record.ImportStatus = request.ImportStatus;
        record.FinalAction = request.FinalAction;
        record.ModifiedBy = actor;
        record.ModifiedAtUtc = DateTimeOffset.UtcNow;

        if (!string.IsNullOrWhiteSpace(request.EvidenceRelativePath))
        {
            var evidence = new EvidenceFile
            {
                UpdateJobId = updateJobId,
                EvidenceType = "SubformatResync",
                RegionCode = record.RegionCode,
                RelatedRecordName = $"{record.ItemType}:{record.ItemDescription}",
                FileName = Path.GetFileName(request.EvidenceRelativePath),
                StoredRelativePath = request.EvidenceRelativePath,
                ContentType = "image/png",
                FileSizeBytes = request.EvidenceFileSizeBytes,
                Sha256Hash = request.EvidenceSha256 ?? string.Empty,
                IsSecretMasked = true,
                CreatedBy = actor
            };
            await _backupRepo.AddEvidenceAsync(evidence, cancellationToken);
            record.EvidenceFileId = evidence.Id;
        }

        if (!verifiedComplete)
        {
            record.StepStatus = WorkflowStepStatus.Failed;
            step.Status = WorkflowStepStatus.Failed;
            job.Status = JobStatus.Blocked;
            job.StatusReason = $"Subformat {record.RegionCode} {GetDisplayItemName(record.ItemType)} verification failed (ImportStatus={request.ImportStatus}, FinalAction={request.FinalAction}).";
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<SubformatRecordDto>.Failure(job.StatusReason);
        }

        record.StepStatus = WorkflowStepStatus.Completed;
        step.Status = WorkflowStepStatus.Completed;
        step.CompletedAtUtc = DateTimeOffset.UtcNow;

        await _subformatRepo.AddExecutionAttemptAsync(new ExecutionAttempt
        {
            UpdateJobId = updateJobId,
            WorkflowStepId = step.Id,
            IdempotencyKey = idempotencyKey,
            AttemptNumber = 1,
            OperationName = "SubformatImport",
            TargetRecordKey = $"{record.RegionCode}:{record.ItemType}",
            Status = "Completed",
            RequiresReconciliation = false,
            FinishedAtUtc = DateTimeOffset.UtcNow,
            CreatedBy = actor
        }, cancellationToken);

        await TryUpdateTrackerSubformatCellAsync(updateJobId, record, actor, cancellationToken);

        // Determine if entire region is now complete or if item continuation checkpoint applies
        var allJobRecords = await _subformatRepo.ListForJobAsync(updateJobId, cancellationToken);
        var regionItems = allJobRecords.Where(r =>
            r.RegionCode.Equals(record.RegionCode, StringComparison.OrdinalIgnoreCase) && !r.IsDeferredForRuleGroup).ToList();

        var regionDone = regionItems.All(r =>
            r.Id == record.Id || r.StepStatus is WorkflowStepStatus.Completed or WorkflowStepStatus.Skipped);

        var itemDisplay = GetDisplayItemName(record.ItemType);
        var itemMsg = $"{record.RegionCode} {itemDisplay} has been resynced.";
        job.Status = regionDone ? JobStatus.PausedRegionApproval : JobStatus.PausedItemConfirmation;
        job.StatusReason = regionDone
            ? $"{record.RegionCode} Subformat resync has been completed."
            : itemMsg;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _approvalService.RequestApprovalAsync(
            updateJobId,
            step.Id,
            regionDone ? ApprovalType.RegionCompletionContinuation : ApprovalType.ItemCompletionContinuation,
            regionDone ? $"{record.RegionCode} Subformat Region Complete" : $"{record.RegionCode} {itemDisplay} Resynced",
            job.StatusReason,
            $"{record.RegionCode}:{record.ItemType}",
            cancellationToken);

        await PublishAsync(job, regionDone ? "SubformatRegionCompleted" : "SubformatItemCompleted", job.StatusReason, true, cancellationToken);

        return Result<SubformatRecordDto>.Success(Map(record));
    }

    public async Task<Result<SubformatResyncSummaryDto>> ContinueCheckpointAsync(
        Guid updateJobId,
        ContinueSubformatCheckpointRequest request,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<SubformatResyncSummaryDto>.Failure("Update job not found.");
        }

        if (request.Decision == ApprovalDecision.Pending)
        {
            return Result<SubformatResyncSummaryDto>.Failure("Explicit continuation decision is required.");
        }

        await _approvalService.DecideAsync(
            request.ApprovalId,
            new SubmitApprovalDecisionRequest(request.Decision, request.Remarks),
            cancellationToken);

        var records = await _subformatRepo.ListForJobAsync(updateJobId, cancellationToken);
        var waitingAbsentItem = records.FirstOrDefault(r =>
            !r.IsPresentInStudio && r.StepStatus == WorkflowStepStatus.WaitingApproval);
        if (waitingAbsentItem is not null && request.Decision == ApprovalDecision.Approved)
        {
            waitingAbsentItem.StepStatus = WorkflowStepStatus.Skipped;
        }

        if (request.Decision == ApprovalDecision.Approved)
        {
            var summary = (await GetSummaryAsync(updateJobId, cancellationToken)).Value!;
            if (summary.AllStandardRegionsCompleted)
            {
                job.Status = JobStatus.RuleGroupResyncRunning;
                job.StatusReason = "All standard Subformat regions completed; ready for Rule Group from GCS resync (PCN remains deferred until Rule Group completes).";
            }
            else
            {
                job.Status = JobStatus.SubformatResyncRunning;
                job.StatusReason = $"Continuing Subformat resync (Active region: {summary.ActiveRegion}).";
            }
        }
        else if (request.Decision == ApprovalDecision.Declined)
        {
            job.Status = JobStatus.Blocked;
            job.StatusReason = "Subformat continuation declined by employee.";
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetSummaryAsync(updateJobId, cancellationToken);
    }

    private async Task<IReadOnlyList<string>> GetOrderedStandardRegionsAsync(Guid updateJobId, CancellationToken cancellationToken)
    {
        var regions = await _preCheckRepo.GetRegionDiscoveriesAsync(updateJobId, cancellationToken);
        return regions
            .Where(r => r.IsIncludedInStandardResync && !r.IsJapan && r.Category == RegionCategory.Geographical)
            .Select(r => r.RegionCodeOrName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private async Task TryUpdateTrackerSubformatCellAsync(
        Guid updateJobId,
        SubformatRecord record,
        string actor,
        CancellationToken cancellationToken)
    {
        var tracker = await _docRepo.GetLatestTrackerForJobAsync(updateJobId, cancellationToken);
        if (tracker?.WorkingCopyPath is null) return;

        var configKey = $"Subformat_{record.ItemType}";
        var mappingCfg = await _configRepo.GetByKeyAsync("TrackerMappings", configKey, cancellationToken);
        if (mappingCfg is null || string.IsNullOrWhiteSpace(mappingCfg.ConfigValueJson)) return;

        try
        {
            using var doc = JsonDocument.Parse(mappingCfg.ConfigValueJson);
            var root = doc.RootElement;
            var sheetName = root.GetProperty("WorksheetName").GetString();
            var regionCol = root.GetProperty("RegionColumn").GetString();
            var targetCol = root.GetProperty("TargetColumn").GetString();
            var statusVal = root.TryGetProperty("StatusValue", out var sv) ? sv.GetString() ?? "Complete" : "Complete";

            if (string.IsNullOrWhiteSpace(sheetName) || string.IsNullOrWhiteSpace(regionCol) || string.IsNullOrWhiteSpace(targetCol)) return;

            var updates = await _trackerWorkbook.UpdateRegionRowCellAsync(
                tracker.WorkingCopyPath, sheetName, regionCol, record.RegionCode, targetCol, statusVal, cancellationToken);

            foreach (var upd in updates)
            {
                await _backupRepo.AddTrackerUpdateAsync(new TrackerUpdate
                {
                    UpdateJobId = updateJobId,
                    TrackerDocumentId = tracker.Id,
                    WorksheetName = upd.WorksheetName,
                    CellAddress = upd.CellAddress,
                    PreviousValue = upd.PreviousValue,
                    NewValue = upd.NewValue,
                    WorkflowStep = WorkflowStepType.SubformatResync,
                    RegionCode = record.RegionCode,
                    CreatedBy = actor
                }, cancellationToken);
            }
        }
        catch (JsonException) { }
    }

    private Task PublishAsync(UpdateJob job, string eventType, string message, bool requiresAction, CancellationToken ct) =>
        _notifications.PublishJobUpdateAsync(
            new WorkflowNotificationDto(job.Id, job.JobReferenceNumber, eventType, job.Status.ToString(), message, requiresAction, DateTimeOffset.UtcNow),
            ct);

    private static string GetDisplayItemName(SubformatItemType itemType) => itemType switch
    {
        SubformatItemType.ReservedData => "Reserved Data",
        _ => itemType.ToString()
    };

    private string GetActor() => string.IsNullOrWhiteSpace(_currentUser.UserName) ? "system" : _currentUser.UserName;

    private static SubformatRecordDto Map(SubformatRecord r) => new(
        r.Id, r.RegionCode, r.ItemType, r.ItemDescription, r.ExecutionOrder,
        r.InitialAction, r.ActionAfterForceResync, r.ImportStatus, r.FinalAction,
        r.IsPresentInStudio, r.IsDeferredForRuleGroup, r.StepStatus);
}
