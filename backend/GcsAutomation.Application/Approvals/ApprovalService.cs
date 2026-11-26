namespace GcsAutomation.Application.Approvals;

using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.Common.Models;
using GcsAutomation.Domain.Approvals;
using GcsAutomation.Domain.Common;

public sealed record PendingApprovalDto(
    Guid Id,
    Guid UpdateJobId,
    ApprovalType ApprovalType,
    string PromptTitle,
    string PromptMessage,
    string RequestedBy,
    DateTimeOffset RequestedAtUtc,
    ApprovalDecision Decision,
    string? RelatedStudioRecord);

public sealed record SubmitApprovalDecisionRequest(
    ApprovalDecision Decision,
    string? EmployeeRemarks);

public interface IApprovalService
{
    Task<IReadOnlyList<PendingApprovalDto>> ListPendingAsync(Guid? updateJobId = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PendingApprovalDto>> ListHistoryAsync(Guid? updateJobId = null, CancellationToken cancellationToken = default);
    Task<Result<PendingApprovalDto>> RequestApprovalAsync(
        Guid updateJobId,
        Guid? workflowStepId,
        ApprovalType approvalType,
        string promptTitle,
        string promptMessage,
        string? relatedStudioRecord = null,
        CancellationToken cancellationToken = default);
    Task<Result<PendingApprovalDto>> DecideAsync(
        Guid approvalId,
        SubmitApprovalDecisionRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Reusable Human Approval Engine. Never auto-approves on timeout; pauses until an authorized employee decides.
/// </summary>
public sealed class ApprovalService : IApprovalService
{
    private readonly IApprovalRepository _approvalRepository;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _auditService;
    private readonly ISecretRedactor _secretRedactor;
    private readonly IUnitOfWork _unitOfWork;

    public ApprovalService(
        IApprovalRepository approvalRepository,
        ICurrentUserService currentUser,
        IAuditService auditService,
        ISecretRedactor secretRedactor,
        IUnitOfWork unitOfWork)
    {
        _approvalRepository = approvalRepository;
        _currentUser = currentUser;
        _auditService = auditService;
        _secretRedactor = secretRedactor;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<PendingApprovalDto>> ListPendingAsync(
        Guid? updateJobId = null,
        CancellationToken cancellationToken = default)
    {
        var items = updateJobId.HasValue
            ? await _approvalRepository.ListPendingForJobAsync(updateJobId.Value, cancellationToken)
            : await _approvalRepository.ListAllPendingAsync(cancellationToken);

        return items.Select(Map).ToList();
    }

    public async Task<IReadOnlyList<PendingApprovalDto>> ListHistoryAsync(
        Guid? updateJobId = null,
        CancellationToken cancellationToken = default)
    {
        var items = await _approvalRepository.ListHistoryAsync(updateJobId, cancellationToken);
        return items.Select(Map).ToList();
    }

    public async Task<Result<PendingApprovalDto>> RequestApprovalAsync(
        Guid updateJobId,
        Guid? workflowStepId,
        ApprovalType approvalType,
        string promptTitle,
        string promptMessage,
        string? relatedStudioRecord = null,
        CancellationToken cancellationToken = default)
    {
        var actor = string.IsNullOrWhiteSpace(_currentUser.UserName) ? "system" : _currentUser.UserName;
        var approval = new WorkflowApproval
        {
            UpdateJobId = updateJobId,
            WorkflowStepId = workflowStepId,
            ApprovalType = approvalType,
            PromptTitle = _secretRedactor.Redact(promptTitle),
            PromptMessage = _secretRedactor.Redact(promptMessage),
            RequestedBy = actor,
            RelatedStudioRecord = relatedStudioRecord,
            CreatedBy = actor
        };

        await _approvalRepository.AddAsync(approval, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditService.RecordAsync(
            updateJobId,
            "ApprovalRequested",
            nameof(WorkflowApproval),
            approval.Id.ToString(),
            $"Requested {approvalType} approval: {approval.PromptTitle}",
            cancellationToken: cancellationToken);

        return Result<PendingApprovalDto>.Success(Map(approval));
    }

    public async Task<Result<PendingApprovalDto>> DecideAsync(
        Guid approvalId,
        SubmitApprovalDecisionRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Decision == ApprovalDecision.Pending)
        {
            return Result<PendingApprovalDto>.Failure("A concrete approval decision (Approved, Declined, or Paused) is required.");
        }

        var approval = await _approvalRepository.GetByIdAsync(approvalId, cancellationToken);
        if (approval is null)
        {
            return Result<PendingApprovalDto>.Failure("Approval request was not found.");
        }

        if (approval.Decision != ApprovalDecision.Pending)
        {
            return Result<PendingApprovalDto>.Failure($"Approval request has already been decided as {approval.Decision}.");
        }

        var actor = string.IsNullOrWhiteSpace(_currentUser.UserName) ? "system" : _currentUser.UserName;
        approval.Decision = request.Decision;
        approval.DecidedBy = actor;
        approval.DecidedAtUtc = DateTimeOffset.UtcNow;
        approval.EmployeeRemarks = _secretRedactor.Redact(request.EmployeeRemarks);
        approval.ModifiedBy = actor;
        approval.ModifiedAtUtc = DateTimeOffset.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditService.RecordAsync(
            approval.UpdateJobId,
            "ApprovalDecided",
            nameof(WorkflowApproval),
            approval.Id.ToString(),
            $"Approval {approval.ApprovalType} decided as {approval.Decision} by {actor}.",
            cancellationToken: cancellationToken);

        return Result<PendingApprovalDto>.Success(Map(approval));
    }

    private static PendingApprovalDto Map(WorkflowApproval a) => new(
        a.Id,
        a.UpdateJobId,
        a.ApprovalType,
        a.PromptTitle,
        a.PromptMessage,
        a.RequestedBy,
        a.RequestedAtUtc,
        a.Decision,
        a.RelatedStudioRecord);
}
