namespace GcsAutomation.IntegrationTests;

using GcsAutomation.Application.Approvals;
using GcsAutomation.Application.Backups;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.Common.Models;
using GcsAutomation.Application.JapanWorkflow;
using GcsAutomation.Application.PreChecks;
using GcsAutomation.Application.SubformatResync;
using GcsAutomation.Application.Trackers;
using GcsAutomation.Domain.Approvals;
using GcsAutomation.Domain.Backups;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Evidence;
using GcsAutomation.Domain.JapanWorkflow;
using GcsAutomation.Domain.PreChecks;
using GcsAutomation.Domain.Regions;
using GcsAutomation.Domain.SubformatResync;
using GcsAutomation.Domain.Tickets;
using GcsAutomation.Domain.Trackers;
using GcsAutomation.Domain.UpdateJobs;

public sealed class Phase8JapanWorkflowTests
{
    [Fact]
    public async Task JapanService_Defaults_To_NotProcessed_And_Enforces_All_Four_Destructive_Gates()
    {
        var jobId = Guid.NewGuid();
        var job = new UpdateJob { Id = jobId, JobReferenceNumber = "GCS-JP-001", Status = JobStatus.JapanReviewRequired };

        var preCheckRepo = new InMemoryPreCheckRepo([
            new RegionDiscovery { UpdateJobId = jobId, SourceScreen = "Subformat from GCS", RegionCodeOrName = "Japan", Category = RegionCategory.Japan, IsJapan = true, IsIncludedInStandardResync = false }
        ]);
        var configRepo = new InMemoryConfigRepo(); // Initially NO approved Japan SOP
        var approvalService = new ApprovalService(new InMemoryApprovalRepo(), new StubUser(), new StubAudit(), new StubRedactor(), new StubUow());

        var service = new JapanWorkflowService(
            new SingleJobRepo(job),
            preCheckRepo,
            new StubSubformatRepo(),
            new StubBackupRepo(),
            new StubDocRepo(),
            new StubTrackerService(),
            configRepo,
            approvalService,
            new StubUser(),
            new StubAudit(),
            new StubNotifications(),
            new StubUow());

        // 1. Default status when Japan is detected without instructions
        var initial = await service.GetStatusAsync(jobId);
        Assert.True(initial.Succeeded);
        Assert.True(initial.Value!.JapanDetectedInStudio);
        Assert.Equal(JapanIsolationPolicy.DefaultNotProcessedStatus, initial.Value.JapanStatusLabel);
        Assert.Equal(WorkflowStepStatus.NotProcessedExplicitInstructionRequired, initial.Value.StepStatus);

        // 2. Destructive cleanup blocked when Japan SOP / backup / permissions are missing
        var blockedDestructive = await service.SubmitExplicitInstructionAsync(
            jobId,
            new SubmitJapanInstructionRequest("Run Japan cleanup", true, true, true));
        Assert.False(blockedDestructive.Succeeded);

        // 3. Configure approved Japan SOP -> submit destructive instruction -> missing backup on approve still blocks -> all 4 gates pass!
        configRepo.AddSop("{\"sopVersion\":\"JP-2026-v1\"}");

        var submitted = await service.SubmitExplicitInstructionAsync(
            jobId,
            new SubmitJapanInstructionRequest("Run Japan cleanup per JP-2026-v1", true, true, true));
        Assert.True(submitted.Succeeded);

        var pending = await approvalService.ListPendingAsync(jobId);
        var jpApproval = Assert.Single(pending, a => a.ApprovalType == ApprovalType.JapanSpecificInstruction);

        var missingBackupApprove = await service.DecideJapanWorkflowAsync(
            jobId,
            new DecideJapanWorkflowRequest(jpApproval.Id, ApprovalDecision.Approved, false, false, true, "Missing backup"));
        Assert.False(missingBackupApprove.Succeeded);

        var authorized = await service.DecideJapanWorkflowAsync(
            jobId,
            new DecideJapanWorkflowRequest(jpApproval.Id, ApprovalDecision.Approved, false, true, true, "All 4 gates verified"));
        Assert.True(authorized.Succeeded);
        Assert.True(authorized.Value!.DestructiveGatesSatisfied);
        Assert.Equal(nameof(JobStatus.FinalApprovalPending), authorized.Value.JobStatus);
    }

    private sealed class SingleJobRepo(UpdateJob job) : IUpdateJobRepository
    {
        public Task<UpdateJob?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(id == job.Id ? job : null);
        public Task<IReadOnlyList<UpdateJob>> ListRecentAsync(int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<UpdateJob>>([job]);
        public Task<bool> HasActiveJobForEnvironmentAsync(Guid customerEnvironmentId, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task AddAsync(UpdateJob j, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryPreCheckRepo(List<RegionDiscovery> regions) : IPreCheckRepository
    {
        public Task ReplacePreCheckDataAsync(Guid updateJobId, StudioVersionCheck versionCheck, ChemAdvisorCheck chemAdvisorCheck, IEnumerable<RegionDiscovery> r, IEnumerable<PreCheckResult> results, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<StudioVersionCheck?> GetLatestVersionCheckAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<StudioVersionCheck?>(null);
        public Task<ChemAdvisorCheck?> GetLatestChemAdvisorCheckAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<ChemAdvisorCheck?>(null);
        public Task<IReadOnlyList<RegionDiscovery>> GetRegionDiscoveriesAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<RegionDiscovery>>(regions);
        public Task<IReadOnlyList<PreCheckResult>> GetPreCheckResultsAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<PreCheckResult>>([]);
    }

    private sealed class InMemoryConfigRepo : IWorkflowConfigurationRepository
    {
        private readonly List<WorkflowConfiguration> _items = [];
        public void AddSop(string json) => _items.Add(new WorkflowConfiguration { Category = "JapanSopPolicy", ConfigKey = "ApprovedSop", ConfigValueJson = json, IsActive = true });
        public Task<IReadOnlyList<WorkflowConfiguration>> ListActiveAsync(string? category = null, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<WorkflowConfiguration>>(_items);
        public Task<WorkflowConfiguration?> GetByKeyAsync(string category, string configKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.FirstOrDefault(c => c.Category == category && c.ConfigKey == configKey));
        public Task UpsertAsync(WorkflowConfiguration configuration, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class StubSubformatRepo : ISubformatResyncRepository
    {
        public Task<IReadOnlyList<SubformatRecord>> ListForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SubformatRecord>>([]);
        public Task<SubformatRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<SubformatRecord?>(null);
        public Task AddRecordsAsync(IEnumerable<SubformatRecord> r, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<ForceResyncApproval?> GetLatestForceResyncForRecordAsync(Guid updateJobId, string moduleName, string regionCode, string recordName, CancellationToken cancellationToken = default) => Task.FromResult<ForceResyncApproval?>(null);
        public Task AddForceResyncApprovalAsync(ForceResyncApproval approval, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<ExecutionAttempt?> GetExecutionAttemptByKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default) => Task.FromResult<ExecutionAttempt?>(null);
        public Task<IReadOnlyList<ExecutionAttempt>> ListAttemptsForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ExecutionAttempt>>([]);
        public Task AddExecutionAttemptAsync(ExecutionAttempt attempt, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddWorkflowStepAsync(WorkflowStep step, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class StubBackupRepo : IBackupRepository
    {
        public Task<IReadOnlyList<BackupRecord>> ListForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<BackupRecord>>([]);
        public Task<BackupRecord?> GetByJobAndRegionAsync(Guid updateJobId, string regionCode, CancellationToken cancellationToken = default) => Task.FromResult<BackupRecord?>(null);
        public Task AddBackupAsync(BackupRecord record, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddEvidenceAsync(EvidenceFile evidence, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddTrackerUpdateAsync(TrackerUpdate update, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class StubDocRepo : IDocumentRepository
    {
        public Task<IReadOnlyList<TicketDocument>> GetTicketsForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<TicketDocument>>([]);
        public Task<TrackerDocument?> GetLatestTrackerForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<TrackerDocument?>(null);
        public Task<RegionInstructionDocument?> GetLatestRegionInstructionForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<RegionInstructionDocument?>(null);
        public Task AddTicketDocumentAsync(TicketDocument document, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddTrackerDocumentAsync(TrackerDocument document, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddRegionInstructionDocumentAsync(RegionInstructionDocument document, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<ExtractedTicketField>> GetExtractedFieldsAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ExtractedTicketField>>([]);
        public Task ReplaceExtractedFieldsAsync(Guid updateJobId, IEnumerable<ExtractedTicketField> f, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class StubTrackerService : ITrackerWorkbookService
    {
        public Task<TrackerWorkbookSchemaDto> DiscoverSchemaAsync(Stream workbookStream, string fileName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<WorksheetPreviewDto> PreviewWorksheetAsync(Stream workbookStream, string? worksheetName = null, int maxRows = 100, int maxColumns = 30, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<(string WorksheetName, string CellAddress, string? PreviousValue, string NewValue)>> UpdateRegionRowCellAsync(string workingCopyRelativePath, string worksheetName, string regionColumnLetter, string regionCode, string targetColumnLetter, string newValue, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<(string, string, string?, string)>>([]);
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

    private sealed class StubUser : ICurrentUserService { public string IdentityId => "op1"; public string UserName => "operator@internal"; public IReadOnlyCollection<string> Roles => ["Operator"]; public bool IsAuthenticated => true; }
    private sealed class StubAudit : IAuditService { public Task RecordAsync(Guid? updateJobId, string eventType, string entityName, string? entityId, string summary, string? metadataJson = null, CancellationToken cancellationToken = default) => Task.CompletedTask; }
    private sealed class StubRedactor : ISecretRedactor { public string Redact(string? input) => input ?? string.Empty; }
    private sealed class StubNotifications : IWorkflowNotificationPublisher { public Task PublishJobUpdateAsync(WorkflowNotificationDto notification, CancellationToken cancellationToken = default) => Task.CompletedTask; }
    private sealed class StubUow : IUnitOfWork { public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1); }
}
