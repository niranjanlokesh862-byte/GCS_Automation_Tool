namespace GcsAutomation.IntegrationTests;

using System.Net;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.Common.Models;
using GcsAutomation.Application.StudioSessions;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Customers;
using GcsAutomation.Domain.StudioSessions;
using GcsAutomation.Domain.UpdateJobs;
using GcsAutomation.Infrastructure.Security;
using GcsAutomation.Infrastructure.StudioSessions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;

public sealed class Phase3StudioConnectionTests
{
    [Fact]
    public async Task StudioUrlValidator_Allows_Allowlisted_Private_IP_And_Blocks_Metadata_And_Unlisted_Hosts()
    {
        var jobId = Guid.NewGuid();
        var job = new UpdateJob
        {
            Id = jobId,
            EnvironmentType = EnvironmentType.NonProduction,
            CustomerEnvironment = new CustomerEnvironment
            {
                Id = Guid.NewGuid(),
                EnvironmentName = "UAT",
                EnvironmentType = EnvironmentType.NonProduction,
                StudioBaseUrl = "https://10.24.18.12/wercs",
                IsAllowlisted = true
            }
        };

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["StudioSecurity:RejectUnlistedDestinations"] = "true",
                ["StudioSecurity:AllowedHostPatterns:0"] = "*.internal.corp",
                ["StudioSecurity:AllowedHostPatterns:1"] = "169.254.169.254"
            })
            .Build();

        var validator = new StudioUrlValidator(
            new FakeJobRepo(job),
            new EmptyConfigRepo(),
            config,
            (host, _) => Task.FromResult<IPAddress[]>(host switch
            {
                "studio.internal.corp" => [IPAddress.Parse("192.168.10.50")],
                _ => [IPAddress.Parse("93.184.216.34")]
            }));

        var privateIpAllowed = await validator.ValidateAsync(jobId, "https://10.24.18.12/wercs");
        Assert.True(privateIpAllowed.IsAllowed);

        var internalPatternAllowed = await validator.ValidateAsync(jobId, "https://studio.internal.corp/login");
        Assert.True(internalPatternAllowed.IsAllowed);

        var metadataBlocked = await validator.ValidateAsync(jobId, "https://169.254.169.254/latest/meta-data");
        Assert.False(metadataBlocked.IsAllowed);

        var unlistedBlocked = await validator.ValidateAsync(jobId, "https://untrusted.example.com/login");
        Assert.False(unlistedBlocked.IsAllowed);

        var embeddedCredsBlocked = await validator.ValidateAsync(jobId, "https://admin:pass@studio.internal.corp/login");
        Assert.False(embeddedCredsBlocked.IsAllowed);
    }

    [Fact]
    public async Task StudioConnectionService_Enforces_Mfa_Pause_Resume_And_Credential_Clearing()
    {
        var jobId = Guid.NewGuid();
        var envId = Guid.NewGuid();
        var job = new UpdateJob
        {
            Id = jobId,
            JobReferenceNumber = "GCS-20261126-MFA",
            CustomerEnvironmentId = envId,
            EnvironmentType = EnvironmentType.NonProduction,
            Status = JobStatus.ReadyForStudioConnection,
            CustomerEnvironment = new CustomerEnvironment
            {
                Id = envId,
                EnvironmentName = "NonProd",
                StudioBaseUrl = "https://studio.internal.corp",
                IsAllowlisted = true
            }
        };

        var credStore = new InMemoryVolatileCredentialStore(DataProtectionProvider.Create("Phase3Tests"));
        var sessionRepo = new InMemorySessionRepo();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["StudioSecurity:RejectUnlistedDestinations"] = "true"
            })
            .Build();

        var validator = new StudioUrlValidator(
            new FakeJobRepo(job),
            new EmptyConfigRepo(),
            config,
            (_, _) => Task.FromResult<IPAddress[]>([IPAddress.Parse("10.10.10.25")]));

        var service = new StudioConnectionService(
            new FakeJobRepo(job),
            sessionRepo,
            validator,
            credStore,
            new StubUser(),
            new StubAudit(),
            new StubNotifications(),
            new StubUow());

        var init = await service.InitiateConnectionAsync(
            jobId,
            new ConnectStudioRequest("https://studio.internal.corp/login", "employee1", "SecretPass!1"));
        Assert.True(init.Succeeded);
        Assert.Equal(StudioSessionState.Initialized, init.Value!.SessionState);
        Assert.NotNull(credStore.Retrieve(jobId));

        var mfaPause = await service.MarkMfaRequiredAsync(jobId, "OTP prompt active");
        Assert.True(mfaPause.Succeeded);
        Assert.Equal(StudioSessionState.AwaitingMfa, mfaPause.Value!.SessionState);
        Assert.True(mfaPause.Value.MfaRequired);
        Assert.Equal(nameof(JobStatus.PausedForMfa), mfaPause.Value.JobStatus);
        Assert.Null(credStore.Retrieve(jobId)); // Cleared immediately after login submission

        var mfaResume = await service.ConfirmMfaCompletedAsync(jobId, "Verified by employee");
        Assert.True(mfaResume.Succeeded);
        Assert.Equal(StudioSessionState.Authenticated, mfaResume.Value!.SessionState);
        Assert.NotNull(mfaResume.Value.MfaCompletedAtUtc);
        Assert.Equal(nameof(JobStatus.PreCheckRunning), mfaResume.Value.JobStatus);

        var closed = await service.DisconnectAsync(jobId, "Completed test");
        Assert.True(closed.Succeeded);
        Assert.Equal(StudioSessionState.Closed, closed.Value!.SessionState);
    }

    [Fact]
    public async Task StudioConnectionService_Blocks_ManagedServices_Routed_Jobs()
    {
        var jobId = Guid.NewGuid();
        var job = new UpdateJob
        {
            Id = jobId,
            Status = JobStatus.RoutedToPmTeam
        };

        var credStore = new InMemoryVolatileCredentialStore(DataProtectionProvider.Create("Phase3Tests"));
        var service = new StudioConnectionService(
            new FakeJobRepo(job),
            new InMemorySessionRepo(),
            new StudioUrlValidator(new FakeJobRepo(job), new EmptyConfigRepo(), new ConfigurationBuilder().Build()),
            credStore,
            new StubUser(),
            new StubAudit(),
            new StubNotifications(),
            new StubUow());

        var result = await service.InitiateConnectionAsync(
            jobId,
            new ConnectStudioRequest("https://studio.internal.corp", "emp", "pw"));

        Assert.False(result.Succeeded);
        Assert.Null(credStore.Retrieve(jobId));
    }

    private sealed class FakeJobRepo(UpdateJob job) : IUpdateJobRepository
    {
        public Task<UpdateJob?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(id == job.Id ? job : null);
        public Task<IReadOnlyList<UpdateJob>> ListRecentAsync(int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<UpdateJob>>([job]);
        public Task<bool> HasActiveJobForEnvironmentAsync(Guid customerEnvironmentId, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);
        public Task AddAsync(UpdateJob j, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class EmptyConfigRepo : IWorkflowConfigurationRepository
    {
        public Task<IReadOnlyList<WorkflowConfiguration>> ListActiveAsync(string? category = null, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<WorkflowConfiguration>>([]);
        public Task<WorkflowConfiguration?> GetByKeyAsync(string category, string configKey, CancellationToken cancellationToken = default) =>
            Task.FromResult<WorkflowConfiguration?>(null);
        public Task UpsertAsync(WorkflowConfiguration configuration, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class InMemorySessionRepo : IStudioSessionRepository
    {
        private readonly List<StudioSessionMetadata> _sessions = [];
        public Task<StudioSessionMetadata?> GetLatestForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_sessions.LastOrDefault(s => s.UpdateJobId == updateJobId));
        public Task AddAsync(StudioSessionMetadata session, CancellationToken cancellationToken = default)
        {
            _sessions.Add(session);
            return Task.CompletedTask;
        }
    }

    private sealed class StubUser : ICurrentUserService
    {
        public string IdentityId => "op1";
        public string UserName => "operator@internal";
        public IReadOnlyCollection<string> Roles => ["Operator"];
        public bool IsAuthenticated => true;
    }

    private sealed class StubAudit : IAuditService
    {
        public Task RecordAsync(Guid? updateJobId, string eventType, string entityName, string? entityId, string summary, string? metadataJson = null, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class StubNotifications : IWorkflowNotificationPublisher
    {
        public Task PublishJobUpdateAsync(WorkflowNotificationDto notification, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class StubUow : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
    }
}
