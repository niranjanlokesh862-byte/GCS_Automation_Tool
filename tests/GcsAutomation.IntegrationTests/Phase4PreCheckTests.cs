namespace GcsAutomation.IntegrationTests;

using System.Text.Json;
using GcsAutomation.Application.Approvals;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.Common.Models;
using GcsAutomation.Application.PreChecks;
using GcsAutomation.Domain.Approvals;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Customers;
using GcsAutomation.Domain.PreChecks;
using GcsAutomation.Domain.Regions;
using GcsAutomation.Domain.UpdateJobs;

public sealed class Phase4PreCheckTests
{
    [Fact]
    public async Task PreCheckService_Separates_Categories_Detects_Mismatch_And_Defers_Pcn()
    {
        var jobId = Guid.NewGuid();
        var job = new UpdateJob
        {
            Id = jobId,
            JobReferenceNumber = "GCS-PC-001",
            RequestedQuarter = "2026Q4",
            ExpectedRegionCount = 5,
            Status = JobStatus.PreCheckRunning,
            CustomerEnvironment = new CustomerEnvironment
            {
                ExpectedStudioVersion = "8.14.2"
            }
        };

        var configRepo = new InMemoryConfigRepo(new WorkflowConfiguration
        {
            Category = "QuarterDefinitions",
            ConfigKey = "OrderedQuarters",
            ConfigValueJson = JsonSerializer.Serialize(new[] { "2026Q1", "2026Q2", "2026Q3", "2026Q4" }),
            IsActive = true
        });

        var preCheckRepo = new InMemoryPreCheckRepo();
        var approvalRepo = new InMemoryApprovalRepo();
        var approvalService = new ApprovalService(approvalRepo, new StubUser(), new StubAudit(), new StubRedactor(), new StubUow());

        var service = new PreCheckService(
            new FakeJobRepo(job),
            preCheckRepo,
            configRepo,
            approvalService,
            new StubUser(),
            new StubAudit(),
            new StubNotifications(),
            new StubUow());

        var observation = new StudioPreCheckObservation(
            DetectedStudioVersion: "8.14.2",
            DetectedStudioPatch: "P3",
            StudioVersionAccessible: true,
            DetectedChemAdvisorQuarter: "2026Q3", // outdated vs 2026Q4
            ChemAdvisorAccessible: true,
            SubformatEntries:
            [
                new("Subformat from GCS", "EU", RegionCategory.Geographical),
                new("Subformat from GCS", "US", RegionCategory.Geographical),
                new("Subformat from GCS", "CA", RegionCategory.Geographical),
                new("Subformat from GCS", "Global"),
                new("Subformat from GCS", "Transportation"),
                new("Subformat from GCS", "PCND"),
                new("Subformat from GCS", "Japan")
            ],
            SubformatScreenAccessible: true,
            RuleGroupEntries:
            [
                new("Rule Group from GCS", "EU", RegionCategory.Geographical),
                new("Rule Group from GCS", "Poison Centre Rules")
            ],
            RuleGroupScreenAccessible: true);

        var evaluated = await service.RecordAndEvaluateAsync(jobId, observation);

        Assert.True(evaluated.Succeeded);
        var summary = evaluated.Value!;

        Assert.Equal(3, summary.DetectedGeographicalRegionCount); // EU, US, CA only — not Global/Transport/PCN/Japan
        Assert.True(summary.HasRegionMismatch);
        Assert.Equal(nameof(JobStatus.PausedRegionMismatch), summary.JobStatus);
        Assert.Equal(CheckStatus.Match, summary.StudioVersion!.Status);
        Assert.Equal(CheckStatus.Mismatch, summary.ChemAdvisor!.Status);
        Assert.True(summary.PcnDetectedForDeferral);
        Assert.Contains(summary.DiscoveredRegions, r => r.IsJapan && !r.IsIncludedInStandardResync);

        var pending = await approvalService.ListPendingAsync(jobId);
        Assert.Contains(pending, a => a.ApprovalType == ApprovalType.RegionCountMismatch);
        Assert.Contains(pending, a => a.ApprovalType == ApprovalType.PreCheckCompletion);

        var approved = await service.DecidePreCheckApprovalAsync(
            jobId,
            new PreCheckApprovalRequest(ApprovalDecision.Approved, "Reviewed mismatch with customer ticket"));
        Assert.True(approved.Succeeded);
        Assert.Equal(nameof(JobStatus.BackupRunning), approved.Value!.JobStatus);
    }

    [Fact]
    public async Task PreCheckService_Marks_Inaccessible_Screens_As_NotVerified_Never_Absent()
    {
        var jobId = Guid.NewGuid();
        var job = new UpdateJob
        {
            Id = jobId,
            JobReferenceNumber = "GCS-PC-002",
            RequestedQuarter = "2026Q4",
            ExpectedRegionCount = 2,
            Status = JobStatus.PreCheckRunning
        };

        var service = new PreCheckService(
            new FakeJobRepo(job),
            new InMemoryPreCheckRepo(),
            new InMemoryConfigRepo(),
            new ApprovalService(new InMemoryApprovalRepo(), new StubUser(), new StubAudit(), new StubRedactor(), new StubUow()),
            new StubUser(),
            new StubAudit(),
            new StubNotifications(),
            new StubUow());

        var observation = new StudioPreCheckObservation(
            null, null, false,
            null, false,
            [], false,
            [], false);

        var res = await service.RecordAndEvaluateAsync(jobId, observation);
        Assert.True(res.Succeeded);
        Assert.Equal(CheckStatus.NotVerified, res.Value!.StudioVersion!.Status);
        Assert.Equal(CheckStatus.NotVerified, res.Value.ChemAdvisor!.Status);
        Assert.Equal(CheckStatus.NotVerified, res.Value.JapanStatus);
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

    private sealed class InMemoryConfigRepo(params WorkflowConfiguration[] items) : IWorkflowConfigurationRepository
    {
        private readonly List<WorkflowConfiguration> _items = [.. items];
        public Task<IReadOnlyList<WorkflowConfiguration>> ListActiveAsync(string? category = null, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<WorkflowConfiguration>>(_items.Where(c => category is null || c.Category == category).ToList());
        public Task<WorkflowConfiguration?> GetByKeyAsync(string category, string configKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.FirstOrDefault(c => c.Category == category && c.ConfigKey == configKey));
        public Task UpsertAsync(WorkflowConfiguration configuration, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryPreCheckRepo : IPreCheckRepository
    {
        private StudioVersionCheck? _v;
        private ChemAdvisorCheck? _c;
        private readonly List<RegionDiscovery> _r = [];
        private readonly List<PreCheckResult> _p = [];

        public Task ReplacePreCheckDataAsync(Guid updateJobId, StudioVersionCheck versionCheck, ChemAdvisorCheck chemAdvisorCheck, IEnumerable<RegionDiscovery> regions, IEnumerable<PreCheckResult> results, CancellationToken cancellationToken = default)
        {
            _v = versionCheck;
            _c = chemAdvisorCheck;
            _r.Clear();
            _r.AddRange(regions);
            _p.Clear();
            _p.AddRange(results);
            return Task.CompletedTask;
        }

        public Task<StudioVersionCheck?> GetLatestVersionCheckAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult(_v);
        public Task<ChemAdvisorCheck?> GetLatestChemAdvisorCheckAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult(_c);
        public Task<IReadOnlyList<RegionDiscovery>> GetRegionDiscoveriesAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<RegionDiscovery>>(_r);
        public Task<IReadOnlyList<PreCheckResult>> GetPreCheckResultsAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<PreCheckResult>>(_p);
    }

    private sealed class InMemoryApprovalRepo : IApprovalRepository
    {
        private readonly List<WorkflowApproval> _items = [];
        public Task<WorkflowApproval?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.FirstOrDefault(x => x.Id == id));
        public Task<IReadOnlyList<WorkflowApproval>> ListPendingForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<WorkflowApproval>>(_items.Where(x => x.UpdateJobId == updateJobId && x.Decision == ApprovalDecision.Pending).ToList());
        public Task<IReadOnlyList<WorkflowApproval>> ListAllPendingAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<WorkflowApproval>>(_items.Where(x => x.Decision == ApprovalDecision.Pending).ToList());
        public Task<IReadOnlyList<WorkflowApproval>> ListHistoryAsync(Guid? updateJobId = null, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<WorkflowApproval>>(_items);
        public Task AddAsync(WorkflowApproval approval, CancellationToken cancellationToken = default) { _items.Add(approval); return Task.CompletedTask; }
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
        public Task RecordAsync(Guid? updateJobId, string eventType, string entityName, string? entityId, string summary, string? metadataJson = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class StubRedactor : ISecretRedactor
    {
        public string Redact(string? input) => input ?? string.Empty;
    }

    private sealed class StubNotifications : IWorkflowNotificationPublisher
    {
        public Task PublishJobUpdateAsync(WorkflowNotificationDto notification, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class StubUow : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask.ContinueWith(_ => 1);
    }
}
