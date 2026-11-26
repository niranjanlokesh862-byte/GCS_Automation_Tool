namespace GcsAutomation.IntegrationTests;

using ClosedXML.Excel;
using GcsAutomation.Application.Approvals;
using GcsAutomation.Application.Backups;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.Common.Models;
using GcsAutomation.Application.PreChecks;
using GcsAutomation.Application.Reports;
using GcsAutomation.Application.RuleGroupResync;
using GcsAutomation.Application.SubformatResync;
using GcsAutomation.Domain.Approvals;
using GcsAutomation.Domain.Audit;
using GcsAutomation.Domain.Backups;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Customers;
using GcsAutomation.Domain.Evidence;
using GcsAutomation.Domain.PreChecks;
using GcsAutomation.Domain.Regions;
using GcsAutomation.Domain.RuleGroupResync;
using GcsAutomation.Domain.SubformatResync;
using GcsAutomation.Domain.Tickets;
using GcsAutomation.Domain.Trackers;
using GcsAutomation.Domain.UpdateJobs;
using GcsAutomation.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;

public sealed class Phase9ReportingTests
{
    [Fact]
    public async Task ReportingService_Generates_Full_Package_Never_Marks_Skipped_Complete_And_Finalizes_Tracker()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "gcs_test_reports_" + Guid.NewGuid().ToString("N"));
        try
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Storage:ImmutableUploadsRoot"] = tempRoot })
                .Build();
            var storage = new LocalImmutableDocumentStorageService(config);
            var jobId = Guid.NewGuid();

            await using var wbStream = new MemoryStream();
            using (var wb = new XLWorkbook())
            {
                wb.Worksheets.Add("Tracker").Cell("A1").Value = "Jurisdiction";
                wb.SaveAs(wbStream);
            }
            wbStream.Position = 0;

            var storedOrig = await storage.SaveImmutableOriginalAsync(jobId, UploadCategory.TrackerTemplate, "customer_tracker.xlsx", wbStream);
            var workingRel = await storage.CreateWorkingCopyAsync(jobId, storedOrig.RelativePath, "customer_tracker.xlsx");
            var trackerDoc = new TrackerDocument
            {
                Id = Guid.NewGuid(),
                UpdateJobId = jobId,
                OriginalFileName = "customer_tracker.xlsx",
                OriginalStoredPath = storedOrig.RelativePath,
                WorkingCopyPath = workingRel,
                OriginalSha256Hash = storedOrig.Sha256Hash
            };

            var job = new UpdateJob
            {
                Id = jobId,
                JobReferenceNumber = "GCS-RPT-001",
                Customer = new Customer { CustomerCode = "ACME", Name = "Sample Corp" },
                TicketNumber = "INC-101",
                RequestedQuarter = "2026Q4",
                StudioUrl = "https://studio.internal",
                Status = JobStatus.FinalApprovalPending
            };

            var preCheckRepo = new InMemoryPreCheckRepo([
                new RegionDiscovery { UpdateJobId = jobId, RegionCodeOrName = "EU", Category = RegionCategory.Geographical },
                new RegionDiscovery { UpdateJobId = jobId, RegionCodeOrName = "Japan", Category = RegionCategory.Japan, IsJapan = true }
            ]);
            var backupRepo = new InMemoryBackupRepo([
                new BackupRecord { UpdateJobId = jobId, RegionCode = "EU", IsVerifiedInStudio = true }
            ]);
            var subformatRepo = new InMemorySubformatRepo([
                new SubformatRecord { UpdateJobId = jobId, RegionCode = "EU", ItemType = SubformatItemType.Supplement, ItemDescription = "Supplement", StepStatus = WorkflowStepStatus.Completed },
                new SubformatRecord { UpdateJobId = jobId, RegionCode = "EU", ItemType = SubformatItemType.Labels, ItemDescription = "Labels", StepStatus = WorkflowStepStatus.Skipped }
            ]);
            var rgRepo = new InMemoryRuleGroupRepo([
                new RuleGroupRecord { UpdateJobId = jobId, RegionOrCategoryName = "EU", Category = RuleGroupCategory.Regional, RuleGroupName = "EU Rules", StepStatus = WorkflowStepStatus.Completed }
            ]);
            var reportingRepo = new InMemoryReportingRepo(
                [new EvidenceFile { Id = Guid.NewGuid(), UpdateJobId = jobId, EvidenceType = "SubformatResync", RegionCode = "EU", FileName = "shot.png", StoredRelativePath = workingRel, ContentType = "image/png", IsSecretMasked = true }],
                [new AuditEvent { Id = Guid.NewGuid(), UpdateJobId = jobId, CorrelationId = "c1", EventType = "JobCreated", ActorIdentity = "op", EntityName = "UpdateJob", Summary = "Created" }]);

            var approvalService = new ApprovalService(new InMemoryApprovalRepo(), new StubUser(), new StubAudit(), new StubRedactor(), new StubUow());

            var service = new ReportingService(
                new SingleJobRepo(job),
                new SingleTrackerDocRepo(trackerDoc),
                storage,
                preCheckRepo,
                backupRepo,
                subformatRepo,
                rgRepo,
                reportingRepo,
                approvalService,
                new StubUser(),
                new StubAudit(),
                new StubNotifications(),
                new StubUow());

            var pkgRes = await service.GetJobReportPackageAsync(jobId);
            Assert.True(pkgRes.Succeeded);
            var pkg = pkgRes.Value!;

            var euRow = Assert.Single(pkg.RegionReport, r => r.RegionOrCategory == "EU");
            Assert.True(euRow.BackupVerified);
            Assert.Contains("Partial", euRow.SubformatProgress); // Skipped Labels is NOT reported as Complete!
            Assert.Contains("Complete", euRow.RuleGroupProgress);

            var jpRow = Assert.Single(pkg.RegionReport, r => r.RegionOrCategory == "Japan");
            Assert.Contains("NOT_PROCESSED", jpRow.SubformatProgress);
            Assert.Contains(pkg.PendingAndBlockedItems, i => i.SourceArea == "Subformat" && i.Status == "Skipped");

            var approved = await service.FinalizeJobApprovalAsync(
                jobId, new FinalApprovalRequest(ApprovalDecision.Approved, "All verified"));
            Assert.True(approved.Succeeded);
            Assert.Equal(nameof(JobStatus.Completed), approved.Value!.JobSummary.JobStatus);
            Assert.True(approved.Value.JobSummary.HasCompletedTrackerCopy);
            Assert.NotNull(trackerDoc.CompletedCopyPath);
            Assert.True(File.Exists(Path.Combine(tempRoot, trackerDoc.CompletedCopyPath!)));
            Assert.True(File.GetAttributes(Path.Combine(tempRoot, storedOrig.RelativePath)).HasFlag(FileAttributes.ReadOnly));

            var csv = await service.ExportAuditCsvAsync(jobId);
            Assert.True(csv.Succeeded);
            Assert.Contains("JobCreated", csv.Value);
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                foreach (var file in Directory.GetFiles(tempRoot, "*", SearchOption.AllDirectories))
                    File.SetAttributes(file, FileAttributes.Normal);
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    private sealed class SingleJobRepo(UpdateJob job) : IUpdateJobRepository
    {
        public Task<UpdateJob?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(id == job.Id ? job : null);
        public Task<IReadOnlyList<UpdateJob>> ListRecentAsync(int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<UpdateJob>>([job]);
        public Task<bool> HasActiveJobForEnvironmentAsync(Guid customerEnvironmentId, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task AddAsync(UpdateJob j, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class SingleTrackerDocRepo(TrackerDocument doc) : IDocumentRepository
    {
        public Task<IReadOnlyList<TicketDocument>> GetTicketsForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<TicketDocument>>([]);
        public Task<TrackerDocument?> GetLatestTrackerForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<TrackerDocument?>(doc);
        public Task<RegionInstructionDocument?> GetLatestRegionInstructionForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<RegionInstructionDocument?>(null);
        public Task AddTicketDocumentAsync(TicketDocument document, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddTrackerDocumentAsync(TrackerDocument document, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddRegionInstructionDocumentAsync(RegionInstructionDocument document, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<ExtractedTicketField>> GetExtractedFieldsAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ExtractedTicketField>>([]);
        public Task ReplaceExtractedFieldsAsync(Guid updateJobId, IEnumerable<ExtractedTicketField> fields, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryPreCheckRepo(List<RegionDiscovery> regions) : IPreCheckRepository
    {
        public Task ReplacePreCheckDataAsync(Guid updateJobId, StudioVersionCheck versionCheck, ChemAdvisorCheck chemAdvisorCheck, IEnumerable<RegionDiscovery> r, IEnumerable<PreCheckResult> results, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<StudioVersionCheck?> GetLatestVersionCheckAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<StudioVersionCheck?>(null);
        public Task<ChemAdvisorCheck?> GetLatestChemAdvisorCheckAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<ChemAdvisorCheck?>(null);
        public Task<IReadOnlyList<RegionDiscovery>> GetRegionDiscoveriesAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<RegionDiscovery>>(regions);
        public Task<IReadOnlyList<PreCheckResult>> GetPreCheckResultsAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<PreCheckResult>>([]);
    }

    private sealed class InMemoryBackupRepo(List<BackupRecord> backups) : IBackupRepository
    {
        public Task<IReadOnlyList<BackupRecord>> ListForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<BackupRecord>>(backups);
        public Task<BackupRecord?> GetByJobAndRegionAsync(Guid updateJobId, string regionCode, CancellationToken cancellationToken = default) => Task.FromResult<BackupRecord?>(null);
        public Task AddBackupAsync(BackupRecord record, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddEvidenceAsync(EvidenceFile evidence, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddTrackerUpdateAsync(TrackerUpdate update, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemorySubformatRepo(List<SubformatRecord> records) : ISubformatResyncRepository
    {
        public Task<IReadOnlyList<SubformatRecord>> ListForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SubformatRecord>>(records);
        public Task<SubformatRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<SubformatRecord?>(null);
        public Task AddRecordsAsync(IEnumerable<SubformatRecord> r, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<ForceResyncApproval?> GetLatestForceResyncForRecordAsync(Guid updateJobId, string moduleName, string regionCode, string recordName, CancellationToken cancellationToken = default) => Task.FromResult<ForceResyncApproval?>(null);
        public Task AddForceResyncApprovalAsync(ForceResyncApproval approval, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<ExecutionAttempt?> GetExecutionAttemptByKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default) => Task.FromResult<ExecutionAttempt?>(null);
        public Task<IReadOnlyList<ExecutionAttempt>> ListAttemptsForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ExecutionAttempt>>([]);
        public Task AddExecutionAttemptAsync(ExecutionAttempt attempt, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddWorkflowStepAsync(WorkflowStep step, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryRuleGroupRepo(List<RuleGroupRecord> records) : IRuleGroupResyncRepository
    {
        public Task<IReadOnlyList<RuleGroupRecord>> ListForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<RuleGroupRecord>>(records);
        public Task<RuleGroupRecord?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<RuleGroupRecord?>(null);
        public Task AddRecordsAsync(IEnumerable<RuleGroupRecord> r, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryReportingRepo(List<EvidenceFile> evidence, List<AuditEvent> audits) : IReportingRepository
    {
        public Task<IReadOnlyList<EvidenceFile>> ListEvidenceForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<EvidenceFile>>(evidence);
        public Task<EvidenceFile?> GetEvidenceByIdAsync(Guid evidenceId, CancellationToken cancellationToken = default) => Task.FromResult(evidence.FirstOrDefault(e => e.Id == evidenceId));
        public Task<IReadOnlyList<AuditEvent>> ListAuditForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<AuditEvent>>(audits);
    }

    private sealed class InMemoryApprovalRepo : IApprovalRepository
    {
        private readonly List<WorkflowApproval> _items = [];
        public Task<WorkflowApproval?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.FirstOrDefault(x => x.Id == id));
        public Task<IReadOnlyList<WorkflowApproval>> ListPendingForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<WorkflowApproval>>(_items);
        public Task<IReadOnlyList<WorkflowApproval>> ListAllPendingAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<WorkflowApproval>>(_items);
        public Task<IReadOnlyList<WorkflowApproval>> ListHistoryAsync(Guid? updateJobId = null, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<WorkflowApproval>>(_items);
        public Task AddAsync(WorkflowApproval approval, CancellationToken cancellationToken = default) { _items.Add(approval); return Task.CompletedTask; }
    }

    private sealed class StubUser : ICurrentUserService { public string IdentityId => "op1"; public string UserName => "operator@internal"; public IReadOnlyCollection<string> Roles => ["Operator"]; public bool IsAuthenticated => true; }
    private sealed class StubAudit : IAuditService { public Task RecordAsync(Guid? updateJobId, string eventType, string entityName, string? entityId, string summary, string? metadataJson = null, CancellationToken cancellationToken = default) => Task.CompletedTask; }
    private sealed class StubRedactor : ISecretRedactor { public string Redact(string? input) => input ?? string.Empty; }
    private sealed class StubNotifications : IWorkflowNotificationPublisher { public Task PublishJobUpdateAsync(WorkflowNotificationDto notification, CancellationToken cancellationToken = default) => Task.CompletedTask; }
    private sealed class StubUow : IUnitOfWork { public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1); }
}
