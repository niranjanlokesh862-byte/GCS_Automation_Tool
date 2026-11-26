namespace GcsAutomation.Application.RuleGroupResync;

using System.Text.Json;
using GcsAutomation.Application.Approvals;
using GcsAutomation.Application.Backups;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.Common.Models;
using GcsAutomation.Application.PreChecks;
using GcsAutomation.Application.SubformatResync;
using GcsAutomation.Application.Trackers;
using GcsAutomation.Domain.Approvals;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Evidence;
using GcsAutomation.Domain.RuleGroupResync;
using GcsAutomation.Domain.Trackers;
using GcsAutomation.Domain.UpdateJobs;

public sealed class RuleGroupResyncService : IRuleGroupResyncService
{
    private readonly IUpdateJobRepository _jobRepo;
    private readonly IPreCheckRepository _preCheckRepo;
    private readonly IRuleGroupResyncRepository _rgRepo;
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

    public RuleGroupResyncService(
        IUpdateJobRepository jobRepo,
        IPreCheckRepository preCheckRepo,
        IRuleGroupResyncRepository rgRepo,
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
        _rgRepo = rgRepo;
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

    public async Task<Result<RuleGroupResyncSummaryDto>> GetSummaryAsync(
        Guid updateJobId,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<RuleGroupResyncSummaryDto>.Failure("Update job not found.");
        }

        var records = (await _rgRepo.ListForJobAsync(updateJobId, cancellationToken))
            .Where(r => !r.IsJapanExcluded)
            .ToList();

        var orderedGroups = records
            .Select(r => r.RegionOrCategoryName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var activeGroup = orderedGroups.FirstOrDefault(grp =>
            records.Where(r => r.RegionOrCategoryName.Equals(grp, StringComparison.OrdinalIgnoreCase))
                .Any(r => r.StepStatus is not WorkflowStepStatus.Completed and not WorkflowStepStatus.Skipped));

        var allCompleted = records.Count > 0 && records.All(r =>
            r.StepStatus is WorkflowStepStatus.Completed or WorkflowStepStatus.Skipped);

        var (hasPcnConflict, conflictMsg) = await EvaluatePcnOrderConflictAsync(updateJobId, cancellationToken);

        var subformats = await _subformatRepo.ListForJobAsync(updateJobId, cancellationToken);
        var deferredPcnReady = allCompleted && subformats.Any(s => s.IsDeferredForRuleGroup);

        return Result<RuleGroupResyncSummaryDto>.Success(new RuleGroupResyncSummaryDto(
            updateJobId,
            job.Status.ToString(),
            orderedGroups,
            activeGroup,
            hasPcnConflict,
            conflictMsg,
            deferredPcnReady,
            records.Select(Map).ToList(),
            allCompleted));
    }

    public async Task<Result<RuleGroupResyncSummaryDto>> InitializeQueueAsync(
        Guid updateJobId,
        InitializeRuleGroupQueueRequest request,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<RuleGroupResyncSummaryDto>.Failure("Update job not found.");
        }

        var existing = await _rgRepo.ListForJobAsync(updateJobId, cancellationToken);
        if (existing.Count > 0)
        {
            return await GetSummaryAsync(updateJobId, cancellationToken);
        }

        var entries = new List<RuleGroupEntryInput>();
        if (request.DiscoveredEntries is { Count: > 0 })
        {
            entries.AddRange(request.DiscoveredEntries);
        }
        else
        {
            var preCheckRegions = await _preCheckRepo.GetRegionDiscoveriesAsync(updateJobId, cancellationToken);
            foreach (var r in preCheckRegions.Where(r => !r.IsJapan && !r.RegionCodeOrName.Contains("Japan", StringComparison.OrdinalIgnoreCase)))
            {
                var cat = MapFromRegionCategory(r.Category);
                entries.Add(new RuleGroupEntryInput(r.RegionCodeOrName, r.RegionCodeOrName, cat));
            }
        }

        var nonJapanEntries = entries
            .Where(e => !e.RegionOrCategoryName.Contains("Japan", StringComparison.OrdinalIgnoreCase)
                     && !e.RuleGroupName.Contains("Japan", StringComparison.OrdinalIgnoreCase)
                     && e.SuggestedCategory != RuleGroupCategory.JapanReserved)
            .ToList();

        if (nonJapanEntries.Count == 0)
        {
            return Result<RuleGroupResyncSummaryDto>.Failure("No non-Japan Rule Group entries available to initialize.");
        }

        var actor = GetActor();
        var toCreate = new List<RuleGroupRecord>();
        var order = 1;
        foreach (var entry in nonJapanEntries)
        {
            var category = entry.SuggestedCategory ?? InferCategory(entry.RegionOrCategoryName, entry.RuleGroupName);
            toCreate.Add(new RuleGroupRecord
            {
                UpdateJobId = updateJobId,
                RegionOrCategoryName = entry.RegionOrCategoryName.Trim(),
                Category = category,
                RuleGroupName = entry.RuleGroupName.Trim(),
                ExecutionOrder = order++,
                IsJapanExcluded = false,
                StepStatus = WorkflowStepStatus.Pending,
                CreatedBy = actor
            });
        }

        await _rgRepo.AddRecordsAsync(toCreate, cancellationToken);

        var (hasPcnConflict, conflictMsg) = await EvaluatePcnOrderConflictAsync(updateJobId, cancellationToken);
        if (hasPcnConflict)
        {
            job.Status = JobStatus.Blocked;
            job.StatusReason = conflictMsg;

            await _approvalService.RequestApprovalAsync(
                updateJobId,
                null,
                ApprovalType.RegionCompletionContinuation,
                "PCN Synchronization Order Conflict Review",
                conflictMsg!,
                "PCN Order",
                cancellationToken);
        }
        else
        {
            job.Status = JobStatus.RuleGroupResyncRunning;
            job.StatusReason = $"Initialized Rule Group resync for {toCreate.Count} non-Japan entry(ies).";
        }

        job.ModifiedBy = actor;
        job.ModifiedAtUtc = DateTimeOffset.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetSummaryAsync(updateJobId, cancellationToken);
    }

    public async Task<Result<RuleGroupRecordDto>> InspectRuleGroupAsync(
        Guid updateJobId,
        InspectRuleGroupRequest request,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        var record = await _rgRepo.GetByIdAsync(request.RuleGroupRecordId, cancellationToken);
        if (job is null || record is null || record.UpdateJobId != updateJobId)
        {
            return Result<RuleGroupRecordDto>.Failure("Rule Group record not found.");
        }

        if (record.IsJapanExcluded || record.RegionOrCategoryName.Contains("Japan", StringComparison.OrdinalIgnoreCase))
        {
            return Result<RuleGroupRecordDto>.Failure("Japan is strictly excluded from standard Rule Group resync.");
        }

        // Enforce single-region-at-a-time rule
        var all = await _rgRepo.ListForJobAsync(updateJobId, cancellationToken);
        var activeRegion = all
            .Where(r => !r.IsJapanExcluded && r.StepStatus is not WorkflowStepStatus.Completed and not WorkflowStepStatus.Skipped)
            .OrderBy(r => r.ExecutionOrder)
            .Select(r => r.RegionOrCategoryName)
            .FirstOrDefault();

        if (activeRegion is not null &&
            !activeRegion.Equals(record.RegionOrCategoryName, StringComparison.OrdinalIgnoreCase))
        {
            return Result<RuleGroupRecordDto>.Failure(
                $"Single-region rule enforced: complete '{activeRegion}' and obtain approval before starting '{record.RegionOrCategoryName}'.");
        }

        var actor = GetActor();
        record.InitialAction = request.ObservedAction?.Trim();
        record.ModifiedBy = actor;
        record.ModifiedAtUtc = DateTimeOffset.UtcNow;

        if (string.Equals(record.InitialAction, "No Change", StringComparison.OrdinalIgnoreCase))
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
                $"Rule Group Force Resync — {record.RegionOrCategoryName}: {record.RuleGroupName}",
                prompt,
                $"{record.RegionOrCategoryName}:{record.RuleGroupName}",
                cancellationToken);

            if (approval.Succeeded)
            {
                await _subformatRepo.AddForceResyncApprovalAsync(new ForceResyncApproval
                {
                    UpdateJobId = updateJobId,
                    WorkflowApprovalId = approval.Value!.Id,
                    ModuleName = "RuleGroup",
                    RegionCode = record.RegionOrCategoryName,
                    RecordName = record.RuleGroupName,
                    ObservedActionBefore = "No Change",
                    Decision = ApprovalDecision.Pending,
                    CreatedBy = actor
                }, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            await PublishAsync(job, "RuleGroupForceResyncRequired", prompt, true, cancellationToken);
            return Result<RuleGroupRecordDto>.Success(Map(record));
        }

        record.StepStatus = WorkflowStepStatus.InProgress;
        job.Status = JobStatus.RuleGroupResyncRunning;
        job.StatusReason = $"Ready to import Rule Group '{record.RuleGroupName}' for '{record.RegionOrCategoryName}'.";
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<RuleGroupRecordDto>.Success(Map(record));
    }

    public async Task<Result<RuleGroupRecordDto>> DecideForceResyncAsync(
        Guid updateJobId,
        DecideRuleGroupForceResyncRequest request,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        var record = await _rgRepo.GetByIdAsync(request.RuleGroupRecordId, cancellationToken);
        if (job is null || record is null || record.UpdateJobId != updateJobId)
        {
            return Result<RuleGroupRecordDto>.Failure("Rule Group record not found.");
        }

        if (request.Decision == ApprovalDecision.Pending)
        {
            return Result<RuleGroupRecordDto>.Failure("Explicit decision is required.");
        }

        var pending = await _approvalService.ListPendingAsync(updateJobId, cancellationToken);
        var matching = pending.FirstOrDefault(a =>
            a.ApprovalType == ApprovalType.ForceResync &&
            (a.RelatedStudioRecord?.Contains(record.RuleGroupName, StringComparison.OrdinalIgnoreCase) ?? false));

        if (matching is not null)
        {
            await _approvalService.DecideAsync(
                matching.Id,
                new SubmitApprovalDecisionRequest(request.Decision, request.Remarks),
                cancellationToken);
        }

        var forceRecord = await _subformatRepo.GetLatestForceResyncForRecordAsync(
            updateJobId, "RuleGroup", record.RegionOrCategoryName, record.RuleGroupName, cancellationToken);
        if (forceRecord is not null)
        {
            forceRecord.Decision = request.Decision;
            forceRecord.ModifiedBy = GetActor();
            forceRecord.ModifiedAtUtc = DateTimeOffset.UtcNow;
        }

        if (request.Decision == ApprovalDecision.Approved)
        {
            record.StepStatus = WorkflowStepStatus.InProgress;
            job.Status = JobStatus.RuleGroupResyncRunning;
            job.StatusReason = $"Force Resync approved for Rule Group '{record.RuleGroupName}'.";
        }
        else if (request.Decision == ApprovalDecision.Declined)
        {
            record.StepStatus = WorkflowStepStatus.Skipped;
            job.Status = JobStatus.PausedRegionApproval;
            job.StatusReason = $"Force Resync declined for Rule Group '{record.RuleGroupName}'.";
        }
        else
        {
            record.StepStatus = WorkflowStepStatus.WaitingApproval;
            job.Status = JobStatus.PausedForceResyncApproval;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<RuleGroupRecordDto>.Success(Map(record));
    }

    public async Task<Result<RuleGroupRecordDto>> RecordImportOutcomeAsync(
        Guid updateJobId,
        RecordRuleGroupImportOutcomeRequest request,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        var record = await _rgRepo.GetByIdAsync(request.RuleGroupRecordId, cancellationToken);
        if (job is null || record is null || record.UpdateJobId != updateJobId)
        {
            return Result<RuleGroupRecordDto>.Failure("Rule Group record not found.");
        }

        if (string.Equals(record.InitialAction, "No Change", StringComparison.OrdinalIgnoreCase))
        {
            var forceApproval = await _subformatRepo.GetLatestForceResyncForRecordAsync(
                updateJobId, "RuleGroup", record.RegionOrCategoryName, record.RuleGroupName, cancellationToken);
            if (forceApproval is null || forceApproval.Decision != ApprovalDecision.Approved)
            {
                return Result<RuleGroupRecordDto>.Failure("Force Resync was not explicitly approved by an employee.");
            }

            if (!string.Equals(request.ActionAfterForceResync?.Trim(), "Import", StringComparison.OrdinalIgnoreCase))
            {
                return Result<RuleGroupRecordDto>.Failure("Action after Force Resync must be confirmed as 'Import'.");
            }
            forceApproval.ObservedActionAfter = request.ActionAfterForceResync;
            forceApproval.ExecutedAtUtc = DateTimeOffset.UtcNow;
        }

        var idempotencyKey = $"{updateJobId:N}:RuleGroup:{record.RegionOrCategoryName}:{record.RuleGroupName}:Complete";
        var existingAttempt = await _subformatRepo.GetExecutionAttemptByKeyAsync(idempotencyKey, cancellationToken);
        if (existingAttempt is not null && existingAttempt.Status == "Completed")
        {
            return Result<RuleGroupRecordDto>.Failure("Duplicate Rule Group import prevented: already verified complete.");
        }

        var actor = GetActor();
        var step = new WorkflowStep
        {
            UpdateJobId = updateJobId,
            StepType = WorkflowStepType.RuleGroupResync,
            StepName = $"{record.RegionOrCategoryName} - {record.RuleGroupName}",
            SequenceOrder = record.ExecutionOrder,
            RegionCode = record.RegionOrCategoryName,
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
                OperationName = "RuleGroupImport",
                TargetRecordKey = $"{record.RegionOrCategoryName}:{record.RuleGroupName}",
                Status = "RequiresReconciliation",
                RequiresReconciliation = true,
                ErrorDetails = request.ErrorDetails ?? "Browser disconnected during Rule Group import.",
                FinishedAtUtc = DateTimeOffset.UtcNow,
                CreatedBy = actor
            }, cancellationToken);

            record.StepStatus = WorkflowStepStatus.Blocked;
            job.Status = JobStatus.Blocked;
            job.StatusReason = "Browser disconnected during Rule Group import. Reconcile Studio state before resuming.";
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<RuleGroupRecordDto>.Failure(job.StatusReason);
        }

        var verified =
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
                EvidenceType = "RuleGroupResync",
                RegionCode = record.RegionOrCategoryName,
                RelatedRecordName = record.RuleGroupName,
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

        if (!verified)
        {
            record.StepStatus = WorkflowStepStatus.Failed;
            step.Status = WorkflowStepStatus.Failed;
            job.Status = JobStatus.Blocked;
            job.StatusReason = $"Rule Group '{record.RuleGroupName}' verification failed (ImportStatus={request.ImportStatus}, FinalAction={request.FinalAction}).";
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<RuleGroupRecordDto>.Failure(job.StatusReason);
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
            OperationName = "RuleGroupImport",
            TargetRecordKey = $"{record.RegionOrCategoryName}:{record.RuleGroupName}",
            Status = "Completed",
            RequiresReconciliation = false,
            FinishedAtUtc = DateTimeOffset.UtcNow,
            CreatedBy = actor
        }, cancellationToken);

        await TryUpdateTrackerRuleGroupCellAsync(updateJobId, record, actor, cancellationToken);

        var all = await _rgRepo.ListForJobAsync(updateJobId, cancellationToken);
        var regionItems = all.Where(r => r.RegionOrCategoryName.Equals(record.RegionOrCategoryName, StringComparison.OrdinalIgnoreCase)).ToList();
        var regionDone = regionItems.All(r => r.Id == record.Id || r.StepStatus is WorkflowStepStatus.Completed or WorkflowStepStatus.Skipped);

        if (regionDone)
        {
            var msg = $"{record.RegionOrCategoryName} Rule Groups have been resynced. Employee approval required before proceeding.";
            job.Status = JobStatus.PausedRegionApproval;
            job.StatusReason = msg;
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _approvalService.RequestApprovalAsync(
                updateJobId,
                step.Id,
                ApprovalType.RegionCompletionContinuation,
                $"{record.RegionOrCategoryName} Rule Group Complete",
                msg,
                record.RegionOrCategoryName,
                cancellationToken);

            await PublishAsync(job, "RuleGroupRegionCompleted", msg, true, cancellationToken);
        }
        else
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result<RuleGroupRecordDto>.Success(Map(record));
    }

    public async Task<Result<RuleGroupResyncSummaryDto>> ContinueAfterRegionAsync(
        Guid updateJobId,
        ContinueRuleGroupRegionRequest request,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<RuleGroupResyncSummaryDto>.Failure("Update job not found.");
        }

        if (request.Decision == ApprovalDecision.Pending)
        {
            return Result<RuleGroupResyncSummaryDto>.Failure("Explicit decision is required.");
        }

        await _approvalService.DecideAsync(
            request.ApprovalId,
            new SubmitApprovalDecisionRequest(request.Decision, request.Remarks),
            cancellationToken);

        if (request.Decision == ApprovalDecision.Approved)
        {
            var summary = (await GetSummaryAsync(updateJobId, cancellationToken)).Value!;
            if (summary.AllCompleted)
            {
                job.Status = JobStatus.JapanReviewRequired;
                job.StatusReason = "All non-Japan Rule Groups resynced. Proceed to Japan controlled review and final reporting.";
            }
            else
            {
                job.Status = JobStatus.RuleGroupResyncRunning;
                job.StatusReason = $"Proceeding to next Rule Group region/category: {summary.ActiveRegionOrCategory}.";
            }
        }
        else if (request.Decision == ApprovalDecision.Declined)
        {
            job.Status = JobStatus.Blocked;
            job.StatusReason = "Rule Group continuation declined by employee.";
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetSummaryAsync(updateJobId, cancellationToken);
    }

    private async Task<(bool HasConflict, string? Message)> EvaluatePcnOrderConflictAsync(
        Guid updateJobId,
        CancellationToken cancellationToken)
    {
        var fields = await _docRepo.GetExtractedFieldsAsync(updateJobId, cancellationToken);
        var ticketPcnOrder = fields.FirstOrDefault(f =>
            f.FieldName.Equals("SpecialSynchronizationOrder", StringComparison.OrdinalIgnoreCase))?.ConfirmedValue
            ?? fields.FirstOrDefault(f => f.FieldName.Equals("SpecialSynchronizationOrder", StringComparison.OrdinalIgnoreCase))?.ExtractedValue;

        if (string.IsNullOrWhiteSpace(ticketPcnOrder))
        {
            return (false, null);
        }

        var sopPolicy = await _configRepo.GetByKeyAsync("PcnOrderingPolicy", "ApprovedOrder", cancellationToken);
        var approvedOrder = sopPolicy?.ConfigValueJson?.Trim('"');

        if (string.IsNullOrWhiteSpace(approvedOrder))
        {
            return (true, $"Ticket specifies custom synchronization order ('{ticketPcnOrder}'), but no approved company SOP PCN order is configured. Authorized review required.");
        }

        if (!ticketPcnOrder.Trim().Equals(approvedOrder.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return (true, $"Ticket synchronization order ('{ticketPcnOrder}') conflicts with approved company SOP ('{approvedOrder}'). Authorized review required.");
        }

        return (false, null);
    }

    private async Task TryUpdateTrackerRuleGroupCellAsync(
        Guid updateJobId,
        RuleGroupRecord record,
        string actor,
        CancellationToken cancellationToken)
    {
        var tracker = await _docRepo.GetLatestTrackerForJobAsync(updateJobId, cancellationToken);
        if (tracker?.WorkingCopyPath is null) return;

        var mappingCfg = await _configRepo.GetByKeyAsync("TrackerMappings", "RuleGroupResync", cancellationToken);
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
                tracker.WorkingCopyPath, sheetName, regionCol, record.RegionOrCategoryName, targetCol, statusVal, cancellationToken);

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
                    WorkflowStep = WorkflowStepType.RuleGroupResync,
                    RegionCode = record.RegionOrCategoryName,
                    CreatedBy = actor
                }, cancellationToken);
            }
        }
        catch (JsonException) { }
    }

    private static RuleGroupCategory MapFromRegionCategory(RegionCategory category) => category switch
    {
        RegionCategory.Geographical => RuleGroupCategory.Regional,
        RegionCategory.Transportation => RuleGroupCategory.TransportationWizard,
        RegionCategory.Global => RuleGroupCategory.GlobalWizard,
        RegionCategory.Pcn => RuleGroupCategory.PcnRelated,
        RegionCategory.Japan => RuleGroupCategory.JapanReserved,
        _ => RuleGroupCategory.Unclassified
    };

    private static RuleGroupCategory InferCategory(string regionOrCat, string name)
    {
        var combined = $"{regionOrCat} {name}";
        if (combined.Contains("Transport", StringComparison.OrdinalIgnoreCase)) return RuleGroupCategory.TransportationWizard;
        if (combined.Contains("Global", StringComparison.OrdinalIgnoreCase)) return RuleGroupCategory.GlobalWizard;
        if (combined.Contains("PCN", StringComparison.OrdinalIgnoreCase) || combined.Contains("Poison Centre", StringComparison.OrdinalIgnoreCase)) return RuleGroupCategory.PcnRelated;
        if (combined.Contains("Japan", StringComparison.OrdinalIgnoreCase)) return RuleGroupCategory.JapanReserved;
        return RuleGroupCategory.Regional;
    }

    private Task PublishAsync(UpdateJob job, string eventType, string message, bool requiresAction, CancellationToken ct) =>
        _notifications.PublishJobUpdateAsync(
            new WorkflowNotificationDto(job.Id, job.JobReferenceNumber, eventType, job.Status.ToString(), message, requiresAction, DateTimeOffset.UtcNow),
            ct);

    private string GetActor() => string.IsNullOrWhiteSpace(_currentUser.UserName) ? "system" : _currentUser.UserName;

    private static RuleGroupRecordDto Map(RuleGroupRecord r) => new(
        r.Id, r.RegionOrCategoryName, r.Category, r.RuleGroupName, r.ExecutionOrder,
        r.InitialAction, r.ActionAfterForceResync, r.ImportStatus, r.FinalAction, r.StepStatus);
}
