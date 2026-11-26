namespace GcsAutomation.IntegrationTests;

using GcsAutomation.Application.Approvals;
using GcsAutomation.Application.Backups;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.Common.Models;
using GcsAutomation.Application.PreChecks;
using GcsAutomation.Application.RuleGroupResync;
using GcsAutomation.Application.SubformatResync;
using GcsAutomation.Application.Trackers;
using GcsAutomation.Domain.Approvals;
using GcsAutomation.Domain.Backups;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Evidence;
using GcsAutomation.Domain.PreChecks;
using GcsAutomation.Domain.Regions;
using GcsAutomation.Domain.RuleGroupResync;
using GcsAutomation.Domain.SubformatResync;
using GcsAutomation.Domain.Tickets;
using GcsAutomation.Domain.Trackers;
using GcsAutomation.Domain.UpdateJobs;

public sealed class Phase7RuleGroupTests
{
    [Fact]
    public async Task RuleGroupService_Processes_One_Region_At_A_Time_Excludes_Japan_And_Detects_Pcn_Conflict()
    {
        var jobId = Guid.NewGuid();
        var job = new UpdateJob { Id = jobId, JobReferenceNumber = "GCS-RG-001", Status = JobStatus.RuleGroupResyncRunning };

        var rgRepo = new InMemoryRuleGroupRepo();
        var subformatRepo = new InMemorySubformatRepo([
            new SubformatRecord { UpdateJobId = jobId, RegionCode = "PCN", ItemType = SubformatItemType.PcnSubformat, ItemDescription = "PCND", IsDeferredForRuleGroup = true, StepStatus = WorkflowStepStatus.Deferred }
        ]);
        var docRepo = new InMemoryDocRepo([
            new ExtractedTicketField
            {
                UpdateJobId = jobId,
                FieldName = "SpecialSynchronizationOrder",
                ExtractedValue = "Poison Centre Rules -> Reserved Templates -> PCND -> PCNM",
                ConfirmedValue = "Poison Centre Rules -> Reserved Templates -> PCND -> PCNM",
                IsConfirmed = true
            }
        ]);

        var approvalRepo = new InMemoryApprovalRepo();
        var approvalService = new ApprovalService(approvalRepo, new StubUser(), new StubAudit(), new StubRedactor(), new StubUow());

        var service = new RuleGroupResyncService(
            new SingleJobRepo(job),
            new StubPreCheckRepo(),
            rgRepo,
            subformatRepo,
            new StubBackupRepo(),
            docRepo,
            new StubTrackerService(),
            new EmptyConfigRepo(), // No approved SOP order configured -> conflict gate triggers!
            approvalService,
            new StubUser(),
            new StubAudit(),
            new StubNotifications(),
            new StubUow());

        var init = await service.InitializeQueueAsync(jobId, new InitializeRuleGroupQueueRequest([
            new RuleGroupEntryInput("EU", "EU Standard Rules", RuleGroupCategory.Regional),
            new RuleGroupEntryInput("Transportation", "Transport Wizard", RuleGroupCategory.TransportationWizard),
            new RuleGroupEntryInput("Japan", "Japan Reserved Rules", RuleGroupCategory.JapanReserved)
        ]));

        Assert.True(init.Succeeded);
        Assert.Equal(2, init.Value!.Records.Count); // Japan excluded
        Assert.True(init.Value.HasPcnOrderConflict);
        Assert.Equal(nameof(JobStatus.Blocked), init.Value.JobStatus);

        var eu = init.Value.Records[0];
        var transport = init.Value.Records[1];

        // Single-region rule: cannot start Transportation before EU finishes
        var skipAhead = await service.InspectRuleGroupAsync(jobId, new InspectRuleGroupRequest(transport.Id, "Import"));
        Assert.False(skipAhead.Succeeded);

        // EU shows No Change -> Force Resync prompt -> approve -> complete -> PausedRegionApproval
        var euInspect = await service.InspectRuleGroupAsync(jobId, new InspectRuleGroupRequest(eu.Id, "No Change"));
        Assert.True(euInspect.Succeeded);
        Assert.Equal(nameof(JobStatus.PausedForceResyncApproval), job.Status.ToString());

        await service.DecideForceResyncAsync(jobId, new DecideRuleGroupForceResyncRequest(eu.Id, ApprovalDecision.Approved, "Approved"));
        var euDone = await service.RecordImportOutcomeAsync(jobId, new RecordRuleGroupImportOutcomeRequest(eu.Id, "Import", "Complete", "No Change"));
        Assert.True(euDone.Succeeded);
        Assert.Equal(nameof(JobStatus.PausedRegionApproval), job.Status.ToString());

        var pending = await approvalService.ListPendingAsync(jobId);
        var euContinueAp = pending.First(a => a.ApprovalType == ApprovalType.RegionCompletionContinuation && a.RelatedStudioRecord == "EU");
        await service.ContinueAfterRegionAsync(jobId, new ContinueRuleGroupRegionRequest(euContinueAp.Id, ApprovalDecision.Approved, "Proceed to Transport"));

        // Complete Transportation wizard -> Deferred PCN ready + advances to JapanReviewRequired
        var trInspect = await service.InspectRuleGroupAsync(jobId, new InspectRuleGroupRequest(transport.Id, "Import"));
        Assert.True(trInspect.Succeeded);
        var trDone = await service.RecordImportOutcomeAsync(jobId, new RecordRuleGroupImportOutcomeRequest(transport.Id, null, "Complete", "No Change"));
        Assert.True(trDone.Succeeded);

        pending = await approvalService.ListPendingAsync(jobId);
        var trContinueAp = pending.First(a => a.ApprovalType == ApprovalType.RegionCompletionContinuation && a.RelatedStudioRecord == "Transportation");
        var finalRg = await service.ContinueAfterRegionAsync(jobId, new ContinueRuleGroupRegionRequest(trContinueAp.Id, ApprovalDecision.Approved, "All Rule Groups Done"));

        Assert.True(finalRg.Succeeded);
        Assert.True(finalRg.Value!.AllCompleted);
        Assert.True(finalRg.Value.DeferredPcnSubformatsReadyForPcnStep);
        Assert.Equal(nameof(JobStatus.JapanReviewRequired), finalRg.Value.JobStatus);
    }

    private sealed class SingleJobRepo(UpdateJob job) : IUpdateJobRepository
    {
        public Task<UpdateJob?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(id == job.Id ? job : null);
        public Task<IReadOnlyList<UpdateJob>> ListRecentAsync(int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<UpdateJob>>([job]);
        public Task<bool> HasActiveJobForEnvironmentAsync(Guid customerEnvironmentId, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task AddAsync(UpdateJob j, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class StubPreCheckRepo : IPreCheckRepository
    {
        public Task ReplacePreCheckDataAsync(Guid updateJobId, StudioVersionCheck versionCheck, ChemAdvisorCheck chemAdvisorCheck, IEnumerable<RegionDiscovery> r, IEnumerable<PreCheckResult> results, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<StudioVersionCheck?> GetLatestVersionCheckAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<StudioVersionCheck?>(null);
        public Task<ChemAdvisorCheck?> GetLatestChemAdvisorCheckAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<ChemAdvisorCheck?>(null);
        public Task<IReadOnlyList<RegionDiscovery>> GetRegionDiscoveriesAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<RegionDiscovery>>([]);
        public Task<IReadOnlyList<PreCheckResult>> GetPreCheckResultsAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<PreCheckResult>>([]);
    }

    private sealed class InMemoryRuleGroupRepo : IRuleGroupResyncRepository
    {
        private readonly List<RuleGroupRecord> _items = [];
        public Task<IReadOnlyList<RuleGroupRecord>> ListForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<RuleGroupRecord>>(_items.OrderBy(r => r.ExecutionOrder).ToList());
        public Task<RuleGroupRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_items.FirstOrDefault(r => r.Id == id));
        public Task AddRecordsAsync(IEnumerable<RuleGroupRecord> records, CancellationToken cancellationToken = default) { _items.AddRange(records); return Task.CompletedTask; }
    }

    private sealed class InMemorySubformatRepo(List<SubformatRecord> records) : ISubformatResyncRepository
    {
        private readonly List<ForceResyncApproval> _force = [];
        private readonly List<ExecutionAttempt> _attempts = [];
        public Task<IReadOnlyList<SubformatRecord>> ListForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SubformatRecord>>(records);
        public Task<SubformatRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<SubformatRecord?>(null);
        public Task AddRecordsAsync(IEnumerable<SubformatRecord> r, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<ForceResyncApproval?> GetLatestForceResyncForRecordAsync(Guid updateJobId, string moduleName, string regionCode, string recordName, CancellationToken cancellationToken = default) =>
            Task.FromResult(_force.LastOrDefault(f => f.ModuleName == moduleName && f.RegionCode == regionCode && f.RecordName == recordName));
        public Task AddForceResyncApprovalAsync(ForceResyncApproval approval, CancellationToken cancellationToken = default) { _force.Add(approval); return Task.CompletedTask; }
        public Task<ExecutionAttempt?> GetExecutionAttemptByKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(_attempts.FirstOrDefault(a => a.IdempotencyKey == idempotencyKey));
        public Task<IReadOnlyList<ExecutionAttempt>> ListAttemptsForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ExecutionAttempt>>(_attempts);
        public Task AddExecutionAttemptAsync(ExecutionAttempt attempt, CancellationToken cancellationToken = default) { _attempts.Add(attempt); return Task.CompletedTask; }
        public Task AddWorkflowStepAsync(WorkflowStep step, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryDocRepo(List<ExtractedTicketField> fields) : IDocumentRepository
    {
        public Task<IReadOnlyList<TicketDocument>> GetTicketsForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<TicketDocument>>([]);
        public Task<TrackerDocument?> GetLatestTrackerForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<TrackerDocument?>(null);
        public Task<RegionInstructionDocument?> GetLatestRegionInstructionForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<RegionInstructionDocument?>(null);
        public Task AddTicketDocumentAsync(TicketDocument document, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddTrackerDocumentAsync(TrackerDocument document, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddRegionInstructionDocumentAsync(RegionInstructionDocument document, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<ExtractedTicketField>> GetExtractedFieldsAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ExtractedTicketField>>(fields);
        public Task ReplaceExtractedFieldsAsync(Guid updateJobId, IEnumerable<ExtractedTicketField> f, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class StubBackupRepo : IBackupRepository
    {
        public Task<IReadOnlyList<BackupRecord>> ListForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<BackupRecord>>([]);
        public Task<BackupRecord?> GetByJobAndRegionAsync(Guid updateJobId, string regionCode, CancellationToken cancellationToken = default) => Task.FromResult<BackupRecord?>(null);
        public Task AddBackupAsync(BackupRecord record, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddEvidenceAsync(EvidenceFile evidence, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddTrackerUpdateAsync(TrackerUpdate update, CancellationToken cancellationToken = default) => Task.CompletedTask;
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
