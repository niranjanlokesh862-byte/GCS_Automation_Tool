namespace GcsAutomation.Application.Reports;

using System.Text;
using GcsAutomation.Application.Approvals;
using GcsAutomation.Application.Backups;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.Common.Models;
using GcsAutomation.Application.PreChecks;
using GcsAutomation.Application.RuleGroupResync;
using GcsAutomation.Application.SubformatResync;
using GcsAutomation.Domain.Audit;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Evidence;
using GcsAutomation.Domain.RuleGroupResync;
using GcsAutomation.Domain.SubformatResync;
using GcsAutomation.Domain.UpdateJobs;

public interface IReportingRepository
{
    Task<IReadOnlyList<EvidenceFile>> ListEvidenceForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default);
    Task<EvidenceFile?> GetEvidenceByIdAsync(Guid evidenceId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuditEvent>> ListAuditForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default);
}

public interface IReportingService
{
    Task<Result<JobReportPackageDto>> GetJobReportPackageAsync(Guid updateJobId, CancellationToken cancellationToken = default);
    Task<Result<string>> FinalizeCompletedTrackerAsync(Guid updateJobId, CancellationToken cancellationToken = default);
    Task<Result<JobReportPackageDto>> FinalizeJobApprovalAsync(Guid updateJobId, FinalApprovalRequest request, CancellationToken cancellationToken = default);
    Task<Result<string>> ExportAuditCsvAsync(Guid updateJobId, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<EvidenceIndexItemDto>>> ListEvidenceAsync(Guid updateJobId, CancellationToken cancellationToken = default);
    Task<Result<(Stream Content, string ContentType, string FileName)>> OpenEvidenceFileAsync(Guid updateJobId, Guid evidenceId, CancellationToken cancellationToken = default);
}

public sealed class ReportingService : IReportingService
{
    private readonly IUpdateJobRepository _jobRepo;
    private readonly IDocumentRepository _docRepo;
    private readonly IDocumentStorageService _storage;
    private readonly IPreCheckRepository _preCheckRepo;
    private readonly IBackupRepository _backupRepo;
    private readonly ISubformatResyncRepository _subformatRepo;
    private readonly IRuleGroupResyncRepository _rgRepo;
    private readonly IReportingRepository _reportingRepo;
    private readonly IApprovalService _approvalService;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;
    private readonly IWorkflowNotificationPublisher _notifications;
    private readonly IUnitOfWork _unitOfWork;

    public ReportingService(
        IUpdateJobRepository jobRepo,
        IDocumentRepository docRepo,
        IDocumentStorageService storage,
        IPreCheckRepository preCheckRepo,
        IBackupRepository backupRepo,
        ISubformatResyncRepository subformatRepo,
        IRuleGroupResyncRepository rgRepo,
        IReportingRepository reportingRepo,
        IApprovalService approvalService,
        ICurrentUserService currentUser,
        IAuditService audit,
        IWorkflowNotificationPublisher notifications,
        IUnitOfWork unitOfWork)
    {
        _jobRepo = jobRepo;
        _docRepo = docRepo;
        _storage = storage;
        _preCheckRepo = preCheckRepo;
        _backupRepo = backupRepo;
        _subformatRepo = subformatRepo;
        _rgRepo = rgRepo;
        _reportingRepo = reportingRepo;
        _approvalService = approvalService;
        _currentUser = currentUser;
        _audit = audit;
        _notifications = notifications;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<JobReportPackageDto>> GetJobReportPackageAsync(
        Guid updateJobId,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<JobReportPackageDto>.Failure("Update job not found.");
        }

        var tracker = await _docRepo.GetLatestTrackerForJobAsync(updateJobId, cancellationToken);
        var regions = await _preCheckRepo.GetRegionDiscoveriesAsync(updateJobId, cancellationToken);
        var backups = await _backupRepo.ListForJobAsync(updateJobId, cancellationToken);
        var subformats = await _subformatRepo.ListForJobAsync(updateJobId, cancellationToken);
        var ruleGroups = await _rgRepo.ListForJobAsync(updateJobId, cancellationToken);
        var pendingApprovals = await _approvalService.ListPendingAsync(updateJobId, cancellationToken);
        var attempts = await _subformatRepo.ListAttemptsForJobAsync(updateJobId, cancellationToken);
        var evidence = await _reportingRepo.ListEvidenceForJobAsync(updateJobId, cancellationToken);
        var audits = await _reportingRepo.ListAuditForJobAsync(updateJobId, cancellationToken);

        var jobSummary = new JobSummaryReportDto(
            job.Id,
            job.JobReferenceNumber,
            job.Customer?.Name ?? string.Empty,
            job.Customer?.CustomerCode ?? string.Empty,
            job.EnvironmentType.ToString(),
            job.CustomerClassification.ToString(),
            job.TicketNumber,
            job.RequestedQuarter,
            job.StudioUrl,
            job.Status.ToString(),
            job.StatusReason,
            job.CreatedAtUtc,
            job.CompletedAtUtc,
            !string.IsNullOrWhiteSpace(tracker?.CompletedCopyPath),
            tracker is null ? null : $"Completed_{tracker.OriginalFileName}");

        // Build Region-wise Completion Report (strictly never marking skipped/unverified/deferred as Complete!)
        var distinctRegions = regions
            .Select(r => (r.RegionCodeOrName, r.Category))
            .Distinct()
            .ToList();

        var regionRows = new List<RegionCompletionReportRow>();
        foreach (var (name, category) in distinctRegions)
        {
            var isJapan = category == RegionCategory.Japan || name.Contains("Japan", StringComparison.OrdinalIgnoreCase);
            var backupVerified = backups.Any(b => b.RegionCode.Equals(name, StringComparison.OrdinalIgnoreCase) && b.IsVerifiedInStudio);

            var sfItems = subformats.Where(s => s.RegionCode.Equals(name, StringComparison.OrdinalIgnoreCase)).ToList();
            var sfProgress = isJapan
                ? "NOT_PROCESSED — EXPLICIT JAPAN INSTRUCTION REQUIRED"
                : FormatProgress(sfItems.Select(s => s.StepStatus));

            var rgItems = ruleGroups.Where(rg => rg.RegionOrCategoryName.Equals(name, StringComparison.OrdinalIgnoreCase)).ToList();
            var rgProgress = isJapan
                ? "NOT_PROCESSED — EXPLICIT JAPAN INSTRUCTION REQUIRED"
                : FormatProgress(rgItems.Select(rg => rg.StepStatus));

            regionRows.Add(new RegionCompletionReportRow(
                name,
                category.ToString(),
                backupVerified,
                sfProgress,
                rgProgress,
                isJapan ? "Isolated Japan workflow" : string.Empty));
        }

        // Pending & Blocked items report
        var pendingBlocked = new List<PendingBlockedItemDto>();
        foreach (var ap in pendingApprovals)
        {
            pendingBlocked.Add(new PendingBlockedItemDto("Approval", ap.PromptTitle, "Pending", ap.PromptMessage));
        }
        foreach (var sf in subformats.Where(s => s.StepStatus is WorkflowStepStatus.Blocked or WorkflowStepStatus.Failed or WorkflowStepStatus.Deferred or WorkflowStepStatus.Skipped or WorkflowStepStatus.WaitingApproval))
        {
            pendingBlocked.Add(new PendingBlockedItemDto("Subformat", $"{sf.RegionCode}: {sf.ItemDescription}", sf.StepStatus.ToString(), sf.ImportStatus ?? "Not completed"));
        }
        foreach (var rg in ruleGroups.Where(r => r.StepStatus is WorkflowStepStatus.Blocked or WorkflowStepStatus.Failed or WorkflowStepStatus.Skipped or WorkflowStepStatus.WaitingApproval))
        {
            pendingBlocked.Add(new PendingBlockedItemDto("RuleGroup", $"{rg.RegionOrCategoryName}: {rg.RuleGroupName}", rg.StepStatus.ToString(), rg.ImportStatus ?? "Not completed"));
        }
        foreach (var att in attempts.Where(a => a.RequiresReconciliation))
        {
            pendingBlocked.Add(new PendingBlockedItemDto("ExecutionAttempt", att.TargetRecordKey, att.Status, att.ErrorDetails ?? "Requires Studio reconciliation"));
        }

        var sfDtos = subformats.Select(r => new SubformatRecordDto(
            r.Id, r.RegionCode, r.ItemType, r.ItemDescription, r.ExecutionOrder,
            r.InitialAction, r.ActionAfterForceResync, r.ImportStatus, r.FinalAction,
            r.IsPresentInStudio, r.IsDeferredForRuleGroup, r.StepStatus)).ToList();

        var rgDtos = ruleGroups.Select(r => new RuleGroupRecordDto(
            r.Id, r.RegionOrCategoryName, r.Category, r.RuleGroupName, r.ExecutionOrder,
            r.InitialAction, r.ActionAfterForceResync, r.ImportStatus, r.FinalAction, r.StepStatus)).ToList();

        var evidenceDtos = evidence.Select(e => new EvidenceIndexItemDto(
            e.Id, e.EvidenceType, e.RegionCode, e.RelatedRecordName, e.FileName,
            e.ContentType, e.FileSizeBytes, e.Sha256Hash, e.IsSecretMasked, e.CapturedAtUtc)).ToList();

        var auditDtos = audits.Select(a => new AuditHistoryItemDto(
            a.Id, a.CorrelationId, a.EventType, a.ActorIdentity, a.EntityName,
            a.EntityId, a.Summary, a.OccurredAtUtc)).ToList();

        return Result<JobReportPackageDto>.Success(new JobReportPackageDto(
            jobSummary, regionRows, sfDtos, rgDtos, pendingBlocked, evidenceDtos, auditDtos));
    }

    public async Task<Result<string>> FinalizeCompletedTrackerAsync(
        Guid updateJobId,
        CancellationToken cancellationToken = default)
    {
        var tracker = await _docRepo.GetLatestTrackerForJobAsync(updateJobId, cancellationToken);
        if (tracker is null)
        {
            return Result<string>.Failure("No uploaded tracker found for this job.");
        }

        var sourcePath = tracker.WorkingCopyPath ?? tracker.OriginalStoredPath;
        var completedPath = await _storage.FinalizeCompletedCopyAsync(updateJobId, sourcePath, tracker.OriginalFileName, cancellationToken);
        tracker.CompletedCopyPath = completedPath;
        tracker.ModifiedBy = GetActor();
        tracker.ModifiedAtUtc = DateTimeOffset.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _audit.RecordAsync(
            updateJobId,
            "CompletedTrackerGenerated",
            nameof(Domain.Trackers.TrackerDocument),
            tracker.Id.ToString(),
            $"Generated completed tracker copy from working copy without altering immutable original '{tracker.OriginalFileName}'.",
            cancellationToken: cancellationToken);

        return Result<string>.Success(completedPath);
    }

    public async Task<Result<JobReportPackageDto>> FinalizeJobApprovalAsync(
        Guid updateJobId,
        FinalApprovalRequest request,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<JobReportPackageDto>.Failure("Update job not found.");
        }

        if (request.Decision == ApprovalDecision.Pending)
        {
            return Result<JobReportPackageDto>.Failure("Explicit final approval decision is required.");
        }

        var approval = await _approvalService.RequestApprovalAsync(
            updateJobId,
            null,
            ApprovalType.FinalJobCompletion,
            "Final Update Job Completion Approval",
            "Confirm final verification, completed tracker, and evidence package.",
            job.JobReferenceNumber,
            cancellationToken);

        if (approval.Succeeded)
        {
            await _approvalService.DecideAsync(
                approval.Value!.Id,
                new SubmitApprovalDecisionRequest(request.Decision, request.Remarks),
                cancellationToken);
        }

        var actor = GetActor();
        if (request.Decision == ApprovalDecision.Approved)
        {
            var tracker = await _docRepo.GetLatestTrackerForJobAsync(updateJobId, cancellationToken);
            if (tracker is not null && string.IsNullOrWhiteSpace(tracker.CompletedCopyPath))
            {
                await FinalizeCompletedTrackerAsync(updateJobId, cancellationToken);
            }

            job.Status = JobStatus.Completed;
            job.CompletedAtUtc = DateTimeOffset.UtcNow;
            job.StatusReason = string.IsNullOrWhiteSpace(request.Remarks)
                ? "Job approved and completed."
                : $"Completed: {request.Remarks.Trim()}";
        }
        else if (request.Decision == ApprovalDecision.Declined)
        {
            job.Status = JobStatus.Blocked;
            job.StatusReason = string.IsNullOrWhiteSpace(request.Remarks)
                ? "Final approval declined."
                : $"Final approval declined: {request.Remarks.Trim()}";
        }
        else
        {
            job.Status = JobStatus.FinalApprovalPending;
            job.StatusReason = "Final approval paused by employee.";
        }

        job.ModifiedBy = actor;
        job.ModifiedAtUtc = DateTimeOffset.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _notifications.PublishJobUpdateAsync(
            new WorkflowNotificationDto(
                updateJobId,
                job.JobReferenceNumber,
                "FinalApprovalDecided",
                job.Status.ToString(),
                job.StatusReason ?? "Final approval recorded.",
                request.Decision != ApprovalDecision.Approved,
                DateTimeOffset.UtcNow),
            cancellationToken);

        return await GetJobReportPackageAsync(updateJobId, cancellationToken);
    }

    public async Task<Result<string>> ExportAuditCsvAsync(
        Guid updateJobId,
        CancellationToken cancellationToken = default)
    {
        var audits = await _reportingRepo.ListAuditForJobAsync(updateJobId, cancellationToken);
        var sb = new StringBuilder();
        sb.AppendLine("Id,OccurredAtUtc,EventType,ActorIdentity,EntityName,EntityId,CorrelationId,Summary");
        foreach (var a in audits)
        {
            sb.AppendLine(string.Join(",",
                CsvEscape(a.Id.ToString()),
                CsvEscape(a.OccurredAtUtc.ToString("O")),
                CsvEscape(a.EventType),
                CsvEscape(a.ActorIdentity),
                CsvEscape(a.EntityName),
                CsvEscape(a.EntityId),
                CsvEscape(a.CorrelationId),
                CsvEscape(a.Summary)));
        }

        return Result<string>.Success(sb.ToString());
    }

    public async Task<Result<IReadOnlyList<EvidenceIndexItemDto>>> ListEvidenceAsync(
        Guid updateJobId,
        CancellationToken cancellationToken = default)
    {
        var items = await _reportingRepo.ListEvidenceForJobAsync(updateJobId, cancellationToken);
        return Result<IReadOnlyList<EvidenceIndexItemDto>>.Success(items.Select(e => new EvidenceIndexItemDto(
            e.Id, e.EvidenceType, e.RegionCode, e.RelatedRecordName, e.FileName,
            e.ContentType, e.FileSizeBytes, e.Sha256Hash, e.IsSecretMasked, e.CapturedAtUtc)).ToList());
    }

    public async Task<Result<(Stream Content, string ContentType, string FileName)>> OpenEvidenceFileAsync(
        Guid updateJobId,
        Guid evidenceId,
        CancellationToken cancellationToken = default)
    {
        var file = await _reportingRepo.GetEvidenceByIdAsync(evidenceId, cancellationToken);
        if (file is null || file.UpdateJobId != updateJobId)
        {
            return Result<(Stream, string, string)>.Failure("Evidence file not found.");
        }

        var stream = await _storage.OpenReadAsync(file.StoredRelativePath, cancellationToken);
        return Result<(Stream, string, string)>.Success((stream, file.ContentType, file.FileName));
    }

    private static string FormatProgress(IEnumerable<WorkflowStepStatus> statuses)
    {
        var list = statuses.ToList();
        if (list.Count == 0) return "Not Started";
        var completed = list.Count(s => s == WorkflowStepStatus.Completed);
        var skippedOrDeferred = list.Count(s => s is WorkflowStepStatus.Skipped or WorkflowStepStatus.Deferred);
        if (completed == list.Count) return $"Complete ({completed}/{list.Count})";
        if (skippedOrDeferred > 0) return $"Partial ({completed} Complete, {skippedOrDeferred} Skipped/Deferred of {list.Count})";
        return $"In Progress ({completed}/{list.Count} Verified)";
    }

    private static string CsvEscape(string? val)
    {
        var s = val ?? string.Empty;
        return $"\"{s.Replace("\"", "\"\"")}\"";
    }

    private string GetActor() => string.IsNullOrWhiteSpace(_currentUser.UserName) ? "system" : _currentUser.UserName;
}
