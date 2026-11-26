namespace GcsAutomation.Application.JapanWorkflow;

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
using GcsAutomation.Domain.JapanWorkflow;
using GcsAutomation.Domain.Trackers;
using GcsAutomation.Domain.UpdateJobs;

public interface IJapanWorkflowService
{
    Task<Result<JapanWorkflowStatusDto>> GetStatusAsync(Guid updateJobId, CancellationToken cancellationToken = default);
    Task<Result<JapanWorkflowStatusDto>> SubmitExplicitInstructionAsync(Guid updateJobId, SubmitJapanInstructionRequest request, CancellationToken cancellationToken = default);
    Task<Result<JapanWorkflowStatusDto>> DecideJapanWorkflowAsync(Guid updateJobId, DecideJapanWorkflowRequest request, CancellationToken cancellationToken = default);
}

public sealed class JapanWorkflowService : IJapanWorkflowService
{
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

    public JapanWorkflowService(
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

    public async Task<Result<JapanWorkflowStatusDto>> GetStatusAsync(
        Guid updateJobId,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<JapanWorkflowStatusDto>.Failure("Update job not found.");
        }

        var regions = await _preCheckRepo.GetRegionDiscoveriesAsync(updateJobId, cancellationToken);
        var japanEntries = regions
            .Where(r => r.IsJapan || r.RegionCodeOrName.Contains("Japan", StringComparison.OrdinalIgnoreCase))
            .Select(r => $"{r.SourceScreen}: {r.RegionCodeOrName}")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var sopCfg = await _configRepo.GetByKeyAsync("JapanSopPolicy", "ApprovedSop", cancellationToken);
        var hasApprovedSop = sopCfg is { IsActive: true } && !string.IsNullOrWhiteSpace(sopCfg.ConfigValueJson);

        var pending = await _approvalService.ListPendingAsync(updateJobId, cancellationToken);
        var japanApproval = pending.FirstOrDefault(a => a.ApprovalType == ApprovalType.JapanSpecificInstruction);

        var detected = japanEntries.Count > 0;
        var statusLabel = !detected
            ? "NOT_APPLICABLE"
            : japanApproval is not null
                ? "AWAITING_EXPLICIT_JAPAN_APPROVAL"
                : JapanIsolationPolicy.DefaultNotProcessedStatus;

        var stepStatus = !detected
            ? WorkflowStepStatus.Skipped
            : JapanIsolationPolicy.GetInitialJapanStepStatus(japanApproval is not null);

        return Result<JapanWorkflowStatusDto>.Success(new JapanWorkflowStatusDto(
            updateJobId,
            job.Status.ToString(),
            detected,
            japanEntries,
            statusLabel,
            stepStatus,
            hasApprovedSop,
            japanApproval?.PromptMessage,
            japanApproval?.RelatedStudioRecord?.Contains("DESTRUCTIVE", StringComparison.OrdinalIgnoreCase) ?? false,
            false));
    }

    public async Task<Result<JapanWorkflowStatusDto>> SubmitExplicitInstructionAsync(
        Guid updateJobId,
        SubmitJapanInstructionRequest request,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<JapanWorkflowStatusDto>.Failure("Update job not found.");
        }

        if (string.IsNullOrWhiteSpace(request.ExplicitInstructions))
        {
            return Result<JapanWorkflowStatusDto>.Failure(JapanIsolationPolicy.DefaultNotProcessedStatus);
        }

        var sopCfg = await _configRepo.GetByKeyAsync("JapanSopPolicy", "ApprovedSop", cancellationToken);
        var hasApprovedSop = sopCfg is { IsActive: true } && !string.IsNullOrWhiteSpace(sopCfg.ConfigValueJson);

        if (request.IncludesDestructiveCleanup &&
            !JapanIsolationPolicy.CanExecuteDestructiveJapanOperation(
                hasApprovedSop,
                request.VerifiedBackupConfirmed,
                hasExplicitAuthorizedApproval: true,
                request.StudioPermissionConfirmed))
        {
            await _audit.RecordAsync(
                updateJobId,
                "JapanDestructiveOperationBlocked",
                nameof(UpdateJob),
                updateJobId.ToString(),
                "Blocked destructive Japan operation: missing approved Japan SOP, verified backup, or policy/Studio permission.",
                cancellationToken: cancellationToken);

            return Result<JapanWorkflowStatusDto>.Failure(
                "Destructive Japan operation blocked: approved Japan SOP, verified backup, explicit authorization, and company/Studio permissions are all required.");
        }

        var actor = GetActor();
        var step = new WorkflowStep
        {
            UpdateJobId = updateJobId,
            StepType = WorkflowStepType.JapanWorkflow,
            StepName = "Japan Controlled Workflow",
            SequenceOrder = 900,
            RegionCode = "Japan",
            Status = WorkflowStepStatus.WaitingApproval,
            StartedAtUtc = DateTimeOffset.UtcNow,
            Notes = request.ExplicitInstructions.Trim(),
            CreatedBy = actor
        };
        await _subformatRepo.AddWorkflowStepAsync(step, cancellationToken);

        job.Status = JobStatus.JapanReviewRequired;
        job.StatusReason = "Explicit Japan instruction submitted; awaiting authorized Japan approval.";
        job.ModifiedBy = actor;
        job.ModifiedAtUtc = DateTimeOffset.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var tag = request.IncludesDestructiveCleanup ? "Japan:DESTRUCTIVE" : "Japan:StandardControlled";
        await _approvalService.RequestApprovalAsync(
            updateJobId,
            step.Id,
            ApprovalType.JapanSpecificInstruction,
            "Japan Explicit Instruction Authorization",
            request.ExplicitInstructions.Trim(),
            tag,
            cancellationToken);

        await _notifications.PublishJobUpdateAsync(
            new WorkflowNotificationDto(
                updateJobId,
                job.JobReferenceNumber,
                "JapanInstructionSubmitted",
                job.Status.ToString(),
                "Explicit Japan instructions awaiting authorized approval.",
                true,
                DateTimeOffset.UtcNow),
            cancellationToken);

        return await GetStatusAsync(updateJobId, cancellationToken);
    }

    public async Task<Result<JapanWorkflowStatusDto>> DecideJapanWorkflowAsync(
        Guid updateJobId,
        DecideJapanWorkflowRequest request,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<JapanWorkflowStatusDto>.Failure("Update job not found.");
        }

        var actor = GetActor();
        if (request.LeaveAsNotProcessed)
        {
            if (request.ApprovalId != Guid.Empty)
            {
                await _approvalService.DecideAsync(
                    request.ApprovalId,
                    new SubmitApprovalDecisionRequest(ApprovalDecision.Declined, JapanIsolationPolicy.DefaultNotProcessedStatus),
                    cancellationToken);
            }

            await TryUpdateTrackerJapanCellAsync(updateJobId, JapanIsolationPolicy.DefaultNotProcessedStatus, actor, cancellationToken);

            job.Status = JobStatus.FinalApprovalPending;
            job.StatusReason = JapanIsolationPolicy.DefaultNotProcessedStatus;
            job.ModifiedBy = actor;
            job.ModifiedAtUtc = DateTimeOffset.UtcNow;
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            await _audit.RecordAsync(
                updateJobId,
                "JapanLeftNotProcessed",
                nameof(UpdateJob),
                updateJobId.ToString(),
                JapanIsolationPolicy.DefaultNotProcessedStatus,
                cancellationToken: cancellationToken);

            return Result<JapanWorkflowStatusDto>.Success(new JapanWorkflowStatusDto(
                updateJobId,
                job.Status.ToString(),
                true,
                ["Japan"],
                JapanIsolationPolicy.DefaultNotProcessedStatus,
                WorkflowStepStatus.NotProcessedExplicitInstructionRequired,
                false,
                null,
                false,
                false));
        }

        if (request.Decision == ApprovalDecision.Pending)
        {
            return Result<JapanWorkflowStatusDto>.Failure("Explicit decision is required.");
        }

        var pending = await _approvalService.ListPendingAsync(updateJobId, cancellationToken);
        var targetApproval = pending.FirstOrDefault(a => a.Id == request.ApprovalId);

        var sopCfg = await _configRepo.GetByKeyAsync("JapanSopPolicy", "ApprovedSop", cancellationToken);
        var hasApprovedSop = sopCfg is { IsActive: true } && !string.IsNullOrWhiteSpace(sopCfg.ConfigValueJson);

        var isDestructive = targetApproval?.RelatedStudioRecord?.Contains("DESTRUCTIVE", StringComparison.OrdinalIgnoreCase) ?? false;
        if (request.Decision == ApprovalDecision.Approved && isDestructive &&
            !JapanIsolationPolicy.CanExecuteDestructiveJapanOperation(
                hasApprovedSop,
                request.HasVerifiedBackup,
                hasExplicitAuthorizedApproval: true,
                request.IsPermittedByCompanyPolicyAndStudio))
        {
            return Result<JapanWorkflowStatusDto>.Failure(
                "Cannot approve destructive Japan cleanup without approved Japan SOP, verified backup, and policy/Studio permission.");
        }

        if (request.Decision == ApprovalDecision.Approved &&
            !JapanIsolationPolicy.CanProcessJapan(targetApproval is not null, hasApprovedSop, true))
        {
            return Result<JapanWorkflowStatusDto>.Failure(
                "Cannot approve Japan processing without explicit instruction and an approved Japan SOP configuration.");
        }

        if (request.ApprovalId != Guid.Empty)
        {
            await _approvalService.DecideAsync(
                request.ApprovalId,
                new SubmitApprovalDecisionRequest(request.Decision, request.Remarks),
                cancellationToken);
        }

        var statusLabel = request.Decision == ApprovalDecision.Approved
            ? "AUTHORIZED_JAPAN_PROCEDURE_APPROVED"
            : JapanIsolationPolicy.DefaultNotProcessedStatus;

        await TryUpdateTrackerJapanCellAsync(updateJobId, statusLabel, actor, cancellationToken);

        job.Status = request.Decision == ApprovalDecision.Approved
            ? JobStatus.FinalApprovalPending
            : JobStatus.Blocked;
        job.StatusReason = statusLabel;
        job.ModifiedBy = actor;
        job.ModifiedAtUtc = DateTimeOffset.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<JapanWorkflowStatusDto>.Success(new JapanWorkflowStatusDto(
            updateJobId,
            job.Status.ToString(),
            true,
            ["Japan"],
            statusLabel,
            request.Decision == ApprovalDecision.Approved ? WorkflowStepStatus.Completed : WorkflowStepStatus.NotProcessedExplicitInstructionRequired,
            hasApprovedSop,
            targetApproval?.PromptMessage,
            isDestructive,
            isDestructive && request.Decision == ApprovalDecision.Approved));
    }

    private async Task TryUpdateTrackerJapanCellAsync(
        Guid updateJobId,
        string statusText,
        string actor,
        CancellationToken cancellationToken)
    {
        var tracker = await _docRepo.GetLatestTrackerForJobAsync(updateJobId, cancellationToken);
        if (tracker?.WorkingCopyPath is null) return;

        var mappingCfg = await _configRepo.GetByKeyAsync("TrackerMappings", "JapanWorkflow", cancellationToken);
        if (mappingCfg is null || string.IsNullOrWhiteSpace(mappingCfg.ConfigValueJson)) return;

        try
        {
            using var doc = JsonDocument.Parse(mappingCfg.ConfigValueJson);
            var root = doc.RootElement;
            var sheetName = root.GetProperty("WorksheetName").GetString();
            var regionCol = root.GetProperty("RegionColumn").GetString();
            var targetCol = root.GetProperty("TargetColumn").GetString();
            if (string.IsNullOrWhiteSpace(sheetName) || string.IsNullOrWhiteSpace(regionCol) || string.IsNullOrWhiteSpace(targetCol)) return;

            var updates = await _trackerWorkbook.UpdateRegionRowCellAsync(
                tracker.WorkingCopyPath, sheetName, regionCol, "Japan", targetCol, statusText, cancellationToken);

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
                    WorkflowStep = WorkflowStepType.JapanWorkflow,
                    RegionCode = "Japan",
                    CreatedBy = actor
                }, cancellationToken);
            }
        }
        catch (JsonException) { }
    }

    private string GetActor() => string.IsNullOrWhiteSpace(_currentUser.UserName) ? "system" : _currentUser.UserName;
}
