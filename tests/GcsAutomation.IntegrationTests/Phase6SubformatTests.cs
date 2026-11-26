namespace GcsAutomation.IntegrationTests;

using GcsAutomation.Application.Approvals;
using GcsAutomation.Application.Backups;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.Common.Models;
using GcsAutomation.Application.PreChecks;
using GcsAutomation.Application.SubformatResync;
using GcsAutomation.Application.Trackers;
using GcsAutomation.Domain.Approvals;
using GcsAutomation.Domain.Backups;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Evidence;
using GcsAutomation.Domain.PreChecks;
using GcsAutomation.Domain.Regions;
using GcsAutomation.Domain.SubformatResync;
using GcsAutomation.Domain.Tickets;
using GcsAutomation.Domain.Trackers;
using GcsAutomation.Domain.UpdateJobs;

public sealed class Phase6SubformatTests
{
    [Fact]
    public async Task SubformatService_Enforces_Order_ForceResync_Absent_Checkpoints_And_Pcn_Deferral()
    {
        var jobId = Guid.NewGuid();
        var job = new UpdateJob { Id = jobId, JobReferenceNumber = "GCS-SF-001", Status = JobStatus.SubformatResyncRunning };

        var preCheckRepo = new InMemoryPreCheckRepo([
            new RegionDiscovery { UpdateJobId = jobId, RegionCodeOrName = "EU", Category = RegionCategory.Geographical, IsIncludedInStandardResync = true },
            new RegionDiscovery { UpdateJobId = jobId, RegionCodeOrName = "Japan", Category = RegionCategory.Japan, IsJapan = true, IsIncludedInStandardResync = false },
            new RegionDiscovery { UpdateJobId = jobId, RegionCodeOrName = "PCND", Category = RegionCategory.Pcn, IsIncludedInStandardResync = false }
        ]);

        var subformatRepo = new InMemorySubformatRepo();
        var approvalRepo = new InMemoryApprovalRepo();
        var approvalService = new ApprovalService(approvalRepo, new StubUser(), new StubAudit(), new StubRedactor(), new StubUow());

        var service = new SubformatResyncService(
            new SingleJobRepo(job),
            preCheckRepo,
            subformatRepo,
            new StubBackupRepo(),
            new StubDocRepo(),
            new StubTrackerService(),
            new EmptyConfigRepo(),
            approvalService,
            new StubUser(),
            new StubAudit(),
            new StubNotifications(),
            new StubUow());

        // 1. Initialize excludes Japan and defers PCN
        var init = await service.InitializeQueueAsync(jobId, new InitializeSubformatQueueRequest(["PCNM"]));
        Assert.True(init.Succeeded);
        Assert.Equal(["EU"], init.Value!.StandardRegions);
        Assert.Equal(4, init.Value.Records.Count); // Supplement, Reference, Labels, ReservedData
        Assert.Equal(2, init.Value.DeferredPcnRecords.Count); // PCNM + PCND
        Assert.All(init.Value.DeferredPcnRecords, d => Assert.Equal(WorkflowStepStatus.Deferred, d.StepStatus));

        // 2. Rejects Japan inspection & rejects out-of-order Reference before Supplement
        var japanErr = await service.InspectItemAsync(jobId, new InspectSubformatItemRequest("Japan", SubformatItemType.Supplement, "Supplement", true, "Import"));
        Assert.False(japanErr.Succeeded);

        var outOfOrder = await service.InspectItemAsync(jobId, new InspectSubformatItemRequest("EU", SubformatItemType.Reference, "Reference", true, "Import"));
        Assert.False(outOfOrder.Succeeded);

        // 3. Supplement absent -> exact notification & checkpoint
        var absentSupp = await service.InspectItemAsync(jobId, new InspectSubformatItemRequest("EU", SubformatItemType.Supplement, "Supplement", false, null));
        Assert.True(absentSupp.Succeeded);
        var pending = await approvalService.ListPendingAsync(jobId);
        var suppAbsentAp = Assert.Single(pending, a => a.PromptMessage == "EU does not contain Supplement.");
        await service.ContinueCheckpointAsync(jobId, new ContinueSubformatCheckpointRequest(suppAbsentAp.Id, ApprovalDecision.Approved, "Acknowledged"));

        // 4. Reference shows No Change -> Force Resync prompt -> blocked until approved -> verified complete -> notification
        var refInspect = await service.InspectItemAsync(jobId, new InspectSubformatItemRequest("EU", SubformatItemType.Reference, "Reference", true, "No Change"));
        Assert.True(refInspect.Succeeded);
        Assert.Equal(nameof(JobStatus.PausedForceResyncApproval), job.Status.ToString());

        var unapprovedImport = await service.RecordImportOutcomeAsync(jobId, new RecordSubformatImportOutcomeRequest(refInspect.Value!.Id, "Import", "Complete", "No Change"));
        Assert.False(unapprovedImport.Succeeded); // Cannot import without Force Resync approval

        await service.DecideForceResyncAsync(jobId, new DecideForceResyncRequest(refInspect.Value.Id, ApprovalDecision.Approved, "Approved force resync"));
        var refDone = await service.RecordImportOutcomeAsync(jobId, new RecordSubformatImportOutcomeRequest(refInspect.Value.Id, "Import", "Complete", "No Change"));
        Assert.True(refDone.Succeeded);
        Assert.Equal(WorkflowStepStatus.Completed, refDone.Value!.StepStatus);

        // Duplicate import blocked by idempotency
        var duplicate = await service.RecordImportOutcomeAsync(jobId, new RecordSubformatImportOutcomeRequest(refInspect.Value.Id, "Import", "Complete", "No Change"));
        Assert.False(duplicate.Succeeded);

        pending = await approvalService.ListPendingAsync(jobId);
        var refAp = Assert.Single(pending, a => a.PromptMessage == "EU Reference has been resynced.");
        await service.ContinueCheckpointAsync(jobId, new ContinueSubformatCheckpointRequest(refAp.Id, ApprovalDecision.Approved, "Continue to Labels"));

        // 5. Labels absent -> confirm -> Reserved Data disconnect requires reconciliation -> then complete -> region done!
        var labelsAbsent = await service.InspectItemAsync(jobId, new InspectSubformatItemRequest("EU", SubformatItemType.Labels, "Labels", false, null));
        Assert.True(labelsAbsent.Succeeded);
        pending = await approvalService.ListPendingAsync(jobId);
        var labelsAp = Assert.Single(pending, a => a.PromptMessage == "EU does not contain Labels.");
        await service.ContinueCheckpointAsync(jobId, new ContinueSubformatCheckpointRequest(labelsAp.Id, ApprovalDecision.Approved, "Skip absent labels"));

        var resInspect = await service.InspectItemAsync(jobId, new InspectSubformatItemRequest("EU", SubformatItemType.ReservedData, "Reserved Data", true, "Import"));
        Assert.True(resInspect.Succeeded);

        var disconnected = await service.RecordImportOutcomeAsync(jobId, new RecordSubformatImportOutcomeRequest(resInspect.Value!.Id, null, "Disconnected", "Unknown", IsDisconnectedOrInterrupted: true, ErrorDetails: "Socket lost"));
        Assert.False(disconnected.Succeeded);
        Assert.Contains(subformatRepo.Attempts, a => a.RequiresReconciliation);

        var resDone = await service.RecordImportOutcomeAsync(jobId, new RecordSubformatImportOutcomeRequest(resInspect.Value.Id, null, "Complete", "No Change"));
        Assert.True(resDone.Succeeded);

        pending = await approvalService.ListPendingAsync(jobId);
        var regionAp = Assert.Single(pending, a => a.PromptMessage == "EU Subformat resync has been completed.");
        var afterRegion = await service.ContinueCheckpointAsync(jobId, new ContinueSubformatCheckpointRequest(regionAp.Id, ApprovalDecision.Approved, "Move to Rule Group"));
        Assert.True(afterRegion.Succeeded);
        Assert.Equal(nameof(JobStatus.RuleGroupResyncRunning), afterRegion.Value!.JobStatus);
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

    private sealed class InMemorySubformatRepo : ISubformatResyncRepository
    {
        private readonly List<SubformatRecord> _records = [];
        private readonly List<ForceResyncApproval> _force = [];
        public List<ExecutionAttempt> Attempts { get; } = [];

        public Task<IReadOnlyList<SubformatRecord>> ListForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SubformatRecord>>(_records.OrderBy(r => r.ExecutionOrder).ToList());
        public Task<SubformatRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_records.FirstOrDefault(r => r.Id == id));
        public Task AddRecordsAsync(IEnumerable<SubformatRecord> records, CancellationToken cancellationToken = default) { _records.AddRange(records); return Task.CompletedTask; }
        public Task<ForceResyncApproval?> GetLatestForceResyncForRecordAsync(Guid updateJobId, string moduleName, string regionCode, string recordName, CancellationToken cancellationToken = default) =>
            Task.FromResult(_force.LastOrDefault(f => f.RegionCode == regionCode && f.RecordName == recordName));
        public Task AddForceResyncApprovalAsync(ForceResyncApproval approval, CancellationToken cancellationToken = default) { _force.Add(approval); return Task.CompletedTask; }
        public Task<ExecutionAttempt?> GetExecutionAttemptByKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(Attempts.FirstOrDefault(a => a.IdempotencyKey == idempotencyKey));
        public Task<IReadOnlyList<ExecutionAttempt>> ListAttemptsForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ExecutionAttempt>>(Attempts);
        public Task AddExecutionAttemptAsync(ExecutionAttempt attempt, CancellationToken cancellationToken = default) { Attempts.Add(attempt); return Task.CompletedTask; }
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
        public Task ReplaceExtractedFieldsAsync(Guid updateJobId, IEnumerable<ExtractedTicketField> fields, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class StubTrackerService : ITrackerWorkbookService
    {
        public Task<TrackerWorkbookSchemaDto> DiscoverSchemaAsync(Stream workbookStream, string fileName, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<WorksheetPreviewDto> PreviewWorksheetAsync(Stream workbookStream, string? worksheetName = null, int maxRows = 100, int maxColumns = 30, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<(string WorksheetName, string CellAddress, string? PreviousValue, string NewValue)>> UpdateRegionRowCellAsync(string workingCopyRelativePath, string worksheetName, string regionColumnLetter, string regionCode, string targetColumnLetter, string newValue, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<(string, string, string?, string)>>([]);
    }

    private sealed class EmptyConfigRepo : IWorkflowConfigurationRepository
    {
        public Task<IReadOnlyList<WorkflowConfiguration>> ListActiveAsync(string? category = null, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<WorkflowConfiguration>>([]);
        public Task<WorkflowConfiguration?> GetByKeyAsync(string category, string configKey, CancellationToken cancellationToken = default) => Task.FromResult<WorkflowConfiguration?>(null);
        public Task UpsertAsync(WorkflowConfiguration configuration, CancellationToken cancellationToken = default) => Task.CompletedTask;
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
