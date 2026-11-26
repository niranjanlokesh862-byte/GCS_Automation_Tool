namespace GcsAutomation.Application.StudioSessions;

using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.Common.Models;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.StudioSessions;
using GcsAutomation.Domain.UpdateJobs;

public sealed class StudioConnectionService : IStudioConnectionService
{
    private static readonly JobStatus[] ConnectableStatuses =
    [
        JobStatus.ReadyForStudioConnection,
        JobStatus.PausedForMfa,
        JobStatus.Blocked,
        JobStatus.Failed
    ];

    private readonly IUpdateJobRepository _jobRepo;
    private readonly IStudioSessionRepository _sessionRepo;
    private readonly IStudioUrlValidator _urlValidator;
    private readonly IVolatileCredentialStore _credentialStore;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;
    private readonly IWorkflowNotificationPublisher _notifications;
    private readonly IUnitOfWork _unitOfWork;

    public StudioConnectionService(
        IUpdateJobRepository jobRepo,
        IStudioSessionRepository sessionRepo,
        IStudioUrlValidator urlValidator,
        IVolatileCredentialStore credentialStore,
        ICurrentUserService currentUser,
        IAuditService audit,
        IWorkflowNotificationPublisher notifications,
        IUnitOfWork unitOfWork)
    {
        _jobRepo = jobRepo;
        _sessionRepo = sessionRepo;
        _urlValidator = urlValidator;
        _credentialStore = credentialStore;
        _currentUser = currentUser;
        _audit = audit;
        _notifications = notifications;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<StudioUrlValidationResult>> ValidateUrlAsync(
        Guid updateJobId,
        string studioUrl,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<StudioUrlValidationResult>.Failure("Update job not found.");
        }

        var outcome = await _urlValidator.ValidateAsync(updateJobId, studioUrl, cancellationToken);
        return Result<StudioUrlValidationResult>.Success(outcome);
    }

    public async Task<Result<StudioSessionStatusDto>> GetLatestSessionAsync(
        Guid updateJobId,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<StudioSessionStatusDto>.Failure("Update job not found.");
        }

        var session = await _sessionRepo.GetLatestForJobAsync(updateJobId, cancellationToken);
        if (session is null)
        {
            return Result<StudioSessionStatusDto>.Failure("No Studio session initiated for this job yet.");
        }

        return Result<StudioSessionStatusDto>.Success(Map(session, job.Status));
    }

    public async Task<Result<StudioSessionStatusDto>> InitiateConnectionAsync(
        Guid updateJobId,
        ConnectStudioRequest request,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<StudioSessionStatusDto>.Failure("Update job not found.");
        }

        if (!ConnectableStatuses.Contains(job.Status))
        {
            return Result<StudioSessionStatusDto>.Failure(
                $"Job status '{job.Status}' is not eligible for Studio connection. Complete ticket confirmation and classification gate first.");
        }

        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
        {
            return Result<StudioSessionStatusDto>.Failure("Studio username and password are required.");
        }

        var urlCheck = await _urlValidator.ValidateAsync(updateJobId, request.StudioUrl, cancellationToken);
        if (!urlCheck.IsAllowed)
        {
            return Result<StudioSessionStatusDto>.Failure(urlCheck.RejectionReason ?? "Target Studio URL is not allowlisted.");
        }

        var actor = GetActor();
        _credentialStore.Store(updateJobId, request.Username, request.Password, TimeSpan.FromMinutes(15));

        var session = new StudioSessionMetadata
        {
            UpdateJobId = updateJobId,
            CustomerEnvironmentId = job.CustomerEnvironmentId,
            TargetStudioUrl = urlCheck.NormalizedUrl!,
            SessionState = StudioSessionState.Initialized,
            MfaRequired = false,
            StartedAtUtc = DateTimeOffset.UtcNow,
            CreatedBy = actor
        };

        await _sessionRepo.AddAsync(session, cancellationToken);
        if (job.Status != JobStatus.ReadyForStudioConnection &&
            JobStateMachine.CanTransition(job.Status, JobStatus.ReadyForStudioConnection))
        {
            job.Status = JobStatus.ReadyForStudioConnection;
        }
        job.StudioUrl = urlCheck.NormalizedUrl!;
        job.StatusReason = "Studio connection initialized; credentials held in protected volatile memory only.";
        job.ModifiedBy = actor;
        job.ModifiedAtUtc = DateTimeOffset.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _audit.RecordAsync(
            updateJobId,
            "StudioConnectionInitiated",
            nameof(StudioSessionMetadata),
            session.Id.ToString(),
            $"Initialized Studio session for '{urlCheck.NormalizedUrl}'. Credentials stored transiently in volatile memory.",
            cancellationToken: cancellationToken);

        await _notifications.PublishJobUpdateAsync(
            new WorkflowNotificationDto(
                updateJobId,
                job.JobReferenceNumber,
                "StudioConnectionInitiated",
                job.Status.ToString(),
                $"Studio connection initialized for {urlCheck.NormalizedUrl}.",
                false,
                DateTimeOffset.UtcNow),
            cancellationToken);

        return Result<StudioSessionStatusDto>.Success(Map(session, job.Status));
    }

    public async Task<Result<StudioSessionStatusDto>> MarkMfaRequiredAsync(
        Guid updateJobId,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        var session = await _sessionRepo.GetLatestForJobAsync(updateJobId, cancellationToken);
        if (job is null || session is null)
        {
            return Result<StudioSessionStatusDto>.Failure("Active Studio session not found.");
        }

        var actor = GetActor();
        _credentialStore.Clear(updateJobId);

        session.SessionState = StudioSessionState.AwaitingMfa;
        session.MfaRequired = true;
        session.MfaPromptedAtUtc = DateTimeOffset.UtcNow;
        session.ModifiedBy = actor;
        session.ModifiedAtUtc = DateTimeOffset.UtcNow;

        JobStateMachine.EnsureCanTransition(job.Status, JobStatus.PausedForMfa);
        job.Status = JobStatus.PausedForMfa;
        job.StatusReason = reason ?? "Manual MFA challenge detected. Employee action required to complete MFA.";
        job.ModifiedBy = actor;
        job.ModifiedAtUtc = DateTimeOffset.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _audit.RecordAsync(
            updateJobId,
            "StudioMfaRequired",
            nameof(StudioSessionMetadata),
            session.Id.ToString(),
            "Workflow paused for manual MFA completion by employee.",
            cancellationToken: cancellationToken);

        await _notifications.PublishJobUpdateAsync(
            new WorkflowNotificationDto(
                updateJobId,
                job.JobReferenceNumber,
                "MfaRequired",
                job.Status.ToString(),
                "Manual MFA challenge required. Please complete MFA in the Studio session and confirm.",
                true,
                DateTimeOffset.UtcNow),
            cancellationToken);

        return Result<StudioSessionStatusDto>.Success(Map(session, job.Status));
    }

    public async Task<Result<StudioSessionStatusDto>> ConfirmMfaCompletedAsync(
        Guid updateJobId,
        string? remarks = null,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        var session = await _sessionRepo.GetLatestForJobAsync(updateJobId, cancellationToken);
        if (job is null || session is null)
        {
            return Result<StudioSessionStatusDto>.Failure("Active Studio session not found.");
        }

        if (job.Status != JobStatus.PausedForMfa && session.SessionState != StudioSessionState.AwaitingMfa)
        {
            return Result<StudioSessionStatusDto>.Failure("Job is not currently paused waiting for MFA.");
        }

        var actor = GetActor();
        session.SessionState = StudioSessionState.Authenticated;
        session.MfaCompletedAtUtc = DateTimeOffset.UtcNow;
        session.ModifiedBy = actor;
        session.ModifiedAtUtc = DateTimeOffset.UtcNow;

        if (JobStateMachine.CanTransition(job.Status, JobStatus.PreCheckRunning))
        {
            job.Status = JobStatus.PreCheckRunning;
        }
        job.StatusReason = string.IsNullOrWhiteSpace(remarks)
            ? "MFA confirmed by employee. Studio access authenticated and ready for Pre-Check."
            : $"MFA confirmed ({remarks.Trim()}). Studio access authenticated.";
        job.ModifiedBy = actor;
        job.ModifiedAtUtc = DateTimeOffset.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _audit.RecordAsync(
            updateJobId,
            "StudioMfaConfirmed",
            nameof(StudioSessionMetadata),
            session.Id.ToString(),
            $"Employee {actor} confirmed manual MFA completion.",
            cancellationToken: cancellationToken);

        await _notifications.PublishJobUpdateAsync(
            new WorkflowNotificationDto(
                updateJobId,
                job.JobReferenceNumber,
                "MfaConfirmed",
                job.Status.ToString(),
                "MFA confirmed; Studio session authenticated.",
                false,
                DateTimeOffset.UtcNow),
            cancellationToken);

        return Result<StudioSessionStatusDto>.Success(Map(session, job.Status));
    }

    public async Task<Result<StudioSessionStatusDto>> DisconnectAsync(
        Guid updateJobId,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<StudioSessionStatusDto>.Failure("Update job not found.");
        }

        _credentialStore.Clear(updateJobId);

        var session = await _sessionRepo.GetLatestForJobAsync(updateJobId, cancellationToken);
        if (session is null)
        {
            return Result<StudioSessionStatusDto>.Failure("No Studio session found to disconnect.");
        }

        var actor = GetActor();
        session.SessionState = StudioSessionState.Closed;
        session.EndedAtUtc = DateTimeOffset.UtcNow;
        session.TerminationReason = string.IsNullOrWhiteSpace(reason) ? "Closed by employee" : reason.Trim();
        session.ModifiedBy = actor;
        session.ModifiedAtUtc = DateTimeOffset.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _audit.RecordAsync(
            updateJobId,
            "StudioSessionClosed",
            nameof(StudioSessionMetadata),
            session.Id.ToString(),
            $"Studio session closed and volatile credentials cleared. Reason: {session.TerminationReason}",
            cancellationToken: cancellationToken);

        return Result<StudioSessionStatusDto>.Success(Map(session, job.Status));
    }

    private string GetActor() =>
        string.IsNullOrWhiteSpace(_currentUser.UserName) ? "system" : _currentUser.UserName;

    private static StudioSessionStatusDto Map(StudioSessionMetadata s, JobStatus jobStatus) => new(
        s.Id,
        s.UpdateJobId,
        s.TargetStudioUrl,
        s.SessionState,
        s.MfaRequired,
        s.MfaPromptedAtUtc,
        s.MfaCompletedAtUtc,
        s.StartedAtUtc,
        s.EndedAtUtc,
        s.TerminationReason,
        jobStatus.ToString());
}
