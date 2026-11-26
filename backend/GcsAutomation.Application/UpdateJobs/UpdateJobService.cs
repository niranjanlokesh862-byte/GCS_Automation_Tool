namespace GcsAutomation.Application.UpdateJobs;

using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.Common.Models;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Customers;
using GcsAutomation.Domain.UpdateJobs;

public sealed record CreateUpdateJobRequest(
    string CustomerCode,
    string CustomerName,
    string EnvironmentName,
    EnvironmentType EnvironmentType,
    CustomerClassification CustomerClassification,
    string TicketNumber,
    string RequestedQuarter,
    string StudioUrl,
    int? ExpectedRegionCount);

public sealed record UpdateJobSummaryDto(
    Guid Id,
    string JobReferenceNumber,
    string CustomerName,
    string CustomerCode,
    EnvironmentType EnvironmentType,
    CustomerClassification CustomerClassification,
    string TicketNumber,
    string RequestedQuarter,
    string StudioUrl,
    int? ExpectedRegionCount,
    JobStatus Status,
    string? StatusReason,
    DateTimeOffset CreatedAtUtc,
    string CreatedBy);

public interface IUpdateJobService
{
    Task<Result<UpdateJobSummaryDto>> CreateJobAsync(CreateUpdateJobRequest request, CancellationToken cancellationToken = default);
    Task<UpdateJobSummaryDto?> GetJobAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UpdateJobSummaryDto>> ListJobsAsync(int take = 50, CancellationToken cancellationToken = default);
}

public sealed class UpdateJobService : IUpdateJobService
{
    private readonly IUpdateJobRepository _jobRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly IUserRepository _userRepository;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _auditService;
    private readonly IWorkflowNotificationPublisher _notifications;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateJobService(
        IUpdateJobRepository jobRepository,
        ICustomerRepository customerRepository,
        IUserRepository userRepository,
        ICurrentUserService currentUser,
        IAuditService auditService,
        IWorkflowNotificationPublisher notifications,
        IUnitOfWork unitOfWork)
    {
        _jobRepository = jobRepository;
        _customerRepository = customerRepository;
        _userRepository = userRepository;
        _currentUser = currentUser;
        _auditService = auditService;
        _notifications = notifications;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<UpdateJobSummaryDto>> CreateJobAsync(
        CreateUpdateJobRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerCode) || string.IsNullOrWhiteSpace(request.CustomerName))
        {
            return Result<UpdateJobSummaryDto>.Failure("Customer code and name are required.");
        }

        if (string.IsNullOrWhiteSpace(request.TicketNumber) || string.IsNullOrWhiteSpace(request.StudioUrl))
        {
            return Result<UpdateJobSummaryDto>.Failure("Ticket number and Studio URL are required.");
        }

        if (!Uri.TryCreate(request.StudioUrl, UriKind.Absolute, out var parsedUri) ||
            (parsedUri.Scheme != Uri.UriSchemeHttps && parsedUri.Scheme != Uri.UriSchemeHttp))
        {
            return Result<UpdateJobSummaryDto>.Failure("Studio URL must be a valid HTTP or HTTPS URI.");
        }

        var actorId = string.IsNullOrWhiteSpace(_currentUser.IdentityId) ? "system" : _currentUser.IdentityId;
        var actorName = string.IsNullOrWhiteSpace(_currentUser.UserName) ? "system" : _currentUser.UserName;

        var user = await _userRepository.GetByExternalIdentityAsync(actorId, cancellationToken);
        if (user is null)
        {
            user = new User
            {
                ExternalIdentityId = actorId,
                UserName = actorName,
                DisplayName = actorName,
                CreatedBy = actorName
            };
            await _userRepository.AddAsync(user, cancellationToken);
        }

        var customer = await _customerRepository.GetByCodeAsync(request.CustomerCode.Trim(), cancellationToken);
        if (customer is null)
        {
            customer = new Customer
            {
                CustomerCode = request.CustomerCode.Trim(),
                Name = request.CustomerName.Trim(),
                DefaultClassification = request.CustomerClassification,
                CreatedBy = actorName
            };
            await _customerRepository.AddCustomerAsync(customer, cancellationToken);
        }

        var env = customer.Environments.FirstOrDefault(e =>
            e.EnvironmentName.Equals(request.EnvironmentName.Trim(), StringComparison.OrdinalIgnoreCase));
        if (env is null)
        {
            env = new CustomerEnvironment
            {
                CustomerId = customer.Id,
                EnvironmentName = request.EnvironmentName.Trim(),
                EnvironmentType = request.EnvironmentType,
                StudioBaseUrl = request.StudioUrl.Trim(),
                IsAllowlisted = false,
                AllowConcurrentJobs = false,
                CreatedBy = actorName
            };
            await _customerRepository.AddEnvironmentAsync(env, cancellationToken);
        }
        else if (!env.AllowConcurrentJobs &&
                 await _jobRepository.HasActiveJobForEnvironmentAsync(env.Id, cancellationToken))
        {
            return Result<UpdateJobSummaryDto>.Failure(
                "An active update job already exists for this Customer Studio environment.");
        }

        var jobRef = $"GCS-{DateTimeOffset.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var job = new UpdateJob
        {
            JobReferenceNumber = jobRef,
            CustomerId = customer.Id,
            Customer = customer,
            CustomerEnvironmentId = env.Id,
            CustomerEnvironment = env,
            AssignedEmployeeId = user.Id,
            AssignedEmployee = user,
            EnvironmentType = request.EnvironmentType,
            CustomerClassification = request.CustomerClassification,
            TicketNumber = request.TicketNumber.Trim(),
            RequestedQuarter = request.RequestedQuarter.Trim(),
            StudioUrl = request.StudioUrl.Trim(),
            ExpectedRegionCount = request.ExpectedRegionCount,
            Status = JobStatus.Draft,
            CreatedBy = actorName
        };

        await _jobRepository.AddAsync(job, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditService.RecordAsync(
            job.Id,
            "UpdateJobCreated",
            nameof(UpdateJob),
            job.Id.ToString(),
            $"Created job {job.JobReferenceNumber} for customer {customer.CustomerCode} ({request.EnvironmentType}).",
            cancellationToken: cancellationToken);

        await _notifications.PublishJobUpdateAsync(
            new WorkflowNotificationDto(
                job.Id,
                job.JobReferenceNumber,
                "JobCreated",
                job.Status.ToString(),
                $"Update job {job.JobReferenceNumber} created.",
                false,
                DateTimeOffset.UtcNow),
            cancellationToken);

        return Result<UpdateJobSummaryDto>.Success(MapSummary(job));
    }

    public async Task<UpdateJobSummaryDto?> GetJobAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var job = await _jobRepository.GetByIdAsync(id, cancellationToken);
        return job is null ? null : MapSummary(job);
    }

    public async Task<IReadOnlyList<UpdateJobSummaryDto>> ListJobsAsync(int take = 50, CancellationToken cancellationToken = default)
    {
        var jobs = await _jobRepository.ListRecentAsync(take, cancellationToken);
        return jobs.Select(MapSummary).ToList();
    }

    private static UpdateJobSummaryDto MapSummary(UpdateJob job) => new(
        job.Id,
        job.JobReferenceNumber,
        job.Customer?.Name ?? string.Empty,
        job.Customer?.CustomerCode ?? string.Empty,
        job.EnvironmentType,
        job.CustomerClassification,
        job.TicketNumber,
        job.RequestedQuarter,
        job.StudioUrl,
        job.ExpectedRegionCount,
        job.Status,
        job.StatusReason,
        job.CreatedAtUtc,
        job.CreatedBy);
}
