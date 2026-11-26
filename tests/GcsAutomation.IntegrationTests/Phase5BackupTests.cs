namespace GcsAutomation.IntegrationTests;

using System.Text.Json;
using ClosedXML.Excel;
using GcsAutomation.Application.Approvals;
using GcsAutomation.Application.Backups;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.Common.Models;
using GcsAutomation.Application.PreChecks;
using GcsAutomation.Domain.Approvals;
using GcsAutomation.Domain.Backups;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Evidence;
using GcsAutomation.Domain.PreChecks;
using GcsAutomation.Domain.Regions;
using GcsAutomation.Domain.Tickets;
using GcsAutomation.Domain.Trackers;
using GcsAutomation.Domain.UpdateJobs;
using GcsAutomation.Infrastructure.Excel;
using GcsAutomation.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;

public sealed class Phase5BackupTests
{
    [Fact]
    public async Task BackupService_Rejects_Japan_Requires_Studio_Verification_And_Updates_Working_Tracker_Only()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "gcs_test_backup_" + Guid.NewGuid().ToString("N"));
        try
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Storage:ImmutableUploadsRoot"] = tempRoot
                })
                .Build();

            var storage = new LocalImmutableDocumentStorageService(config);
            var trackerService = new ClosedXmlTrackerWorkbookService(storage);
            var jobId = Guid.NewGuid();

            await using var wbStream = BuildTrackerStream();
            var storedOrig = await storage.SaveImmutableOriginalAsync(jobId, UploadCategory.TrackerTemplate, "tracker.xlsx", wbStream);
            var workingRel = await storage.CreateWorkingCopyAsync(jobId, storedOrig.RelativePath, "tracker.xlsx");

            var trackerDoc = new TrackerDocument
            {
                Id = Guid.NewGuid(),
                UpdateJobId = jobId,
                OriginalFileName = "tracker.xlsx",
                OriginalStoredPath = storedOrig.RelativePath,
                WorkingCopyPath = workingRel,
                OriginalSha256Hash = storedOrig.Sha256Hash
            };

            var job = new UpdateJob
            {
                Id = jobId,
                JobReferenceNumber = "GCS-BK-001",
                Status = JobStatus.BackupRunning
            };

            var preCheckRepo = new InMemoryPreCheckRepo([
                new RegionDiscovery { UpdateJobId = jobId, RegionCodeOrName = "EU", Category = RegionCategory.Geographical, IsIncludedInStandardResync = true },
                new RegionDiscovery { UpdateJobId = jobId, RegionCodeOrName = "Japan", Category = RegionCategory.Japan, IsJapan = true, IsIncludedInStandardResync = false }
            ]);

            var configRepo = new InMemoryConfigRepo([
                new WorkflowConfiguration
                {
                    Category = "BackupSopConfig",
                    ConfigKey = "DefaultPolicy",
                    ConfigValueJson = JsonSerializer.Serialize(new BackupSopPolicy("OLDGHS", "Old_GHS_", "yy/MM/dd", "GHS (Authoring)")),
                    IsActive = true
                },
                new WorkflowConfiguration
                {
                    Category = "TrackerMappings",
                    ConfigKey = "OldAuthoringTemplateBackup",
                    ConfigValueJson = "{\"WorksheetName\":\"Tracker\",\"RegionColumn\":\"A\",\"TargetColumn\":\"B\",\"StatusValue\":\"Backed Up\"}",
                    IsActive = true
                }
            ]);

            var backupRepo = new InMemoryBackupRepo();
            var docRepo = new SingleTrackerDocRepo(trackerDoc);
            var approvalService = new ApprovalService(new InMemoryApprovalRepo(), new StubUser(), new StubAudit(), new StubRedactor(), new StubUow());

            var service = new TemplateBackupService(
                new SingleJobRepo(job),
                preCheckRepo,
                backupRepo,
                docRepo,
                storage,
                trackerService,
                configRepo,
                approvalService,
                new StubUser(),
                new StubAudit(),
                new StubNotifications(),
                new StubUow());

            // 1. Japan must be rejected from standard backup loop
            var japanRejected = await service.RecordBackupOutcomeAsync(
                jobId,
                new RecordRegionBackupInput("Japan", "OLDGHS", "Old_GHS_26/11/26", "GHS (Authoring)", true, "OK"));
            Assert.False(japanRejected.Succeeded);

            // 2. Unverified backup blocks approval confirmation
            var unverified = await service.RecordBackupOutcomeAsync(
                jobId,
                new RecordRegionBackupInput("EU", "OLDGHS", "Old_GHS_26/11/26", "GHS (Authoring)", false, "Pending"));
            Assert.True(unverified.Succeeded);
            Assert.False(unverified.Value!.IsVerifiedInStudio);

            var blockedConfirm = await service.ConfirmBackupCompletionAsync(
                jobId, new ConfirmBackupsRequest(ApprovalDecision.Approved, "Try premature approve"));
            Assert.False(blockedConfirm.Succeeded);

            // 3. Verified backup updates working copy (preserving formula in C2 & original immutability)
            var verified = await service.RecordBackupOutcomeAsync(
                jobId,
                new RecordRegionBackupInput("EU", "OLDGHS", "Old_GHS_26/11/26", "GHS (Authoring)", true, "Complete"));
            Assert.True(verified.Succeeded);
            Assert.True(verified.Value!.IsVerifiedInStudio);
            Assert.Single(backupRepo.TrackerUpdates);

            var approved = await service.ConfirmBackupCompletionAsync(
                jobId, new ConfirmBackupsRequest(ApprovalDecision.Approved, "Verified EU backup"));
            Assert.True(approved.Succeeded);
            Assert.Equal(nameof(JobStatus.SubformatResyncRunning), approved.Value!.JobStatus);

            // Verify working workbook preserved formula and updated cell B2, while original stayed untouched
            using (var workingWb = new XLWorkbook(Path.Combine(tempRoot, workingRel)))
            {
                var ws = workingWb.Worksheet("Tracker");
                Assert.Contains("Backed Up (Old_GHS_26/11/26)", ws.Cell("B2").GetString());
                Assert.True(ws.Cell("C2").HasFormula);
            }

            using (var origWb = new XLWorkbook(Path.Combine(tempRoot, storedOrig.RelativePath)))
            {
                Assert.Equal("Pending", origWb.Worksheet("Tracker").Cell("B2").GetString());
            }
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                foreach (var file in Directory.GetFiles(tempRoot, "*", SearchOption.AllDirectories))
                {
                    File.SetAttributes(file, FileAttributes.Normal);
                }
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    private static MemoryStream BuildTrackerStream()
    {
        var ms = new MemoryStream();
        using (var wb = new XLWorkbook())
        {
            var ws = wb.Worksheets.Add("Tracker");
            ws.Cell("A1").Value = "Jurisdiction";
            ws.Cell("B1").Value = "Backup";
            ws.Cell("A2").Value = "EU";
            ws.Cell("B2").Value = "Pending";
            ws.Cell("C2").FormulaA1 = "COUNTA(A2:A2)";
            wb.SaveAs(ms);
        }
        ms.Position = 0;
        return ms;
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

    private sealed class InMemoryBackupRepo : IBackupRepository
    {
        private readonly List<BackupRecord> _backups = [];
        public List<TrackerUpdate> TrackerUpdates { get; } = [];
        public Task<IReadOnlyList<BackupRecord>> ListForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<BackupRecord>>(_backups);
        public Task<BackupRecord?> GetByJobAndRegionAsync(Guid updateJobId, string regionCode, CancellationToken cancellationToken = default) => Task.FromResult(_backups.FirstOrDefault(b => b.RegionCode == regionCode));
        public Task AddBackupAsync(BackupRecord record, CancellationToken cancellationToken = default) { _backups.Add(record); return Task.CompletedTask; }
        public Task AddEvidenceAsync(EvidenceFile evidence, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddTrackerUpdateAsync(TrackerUpdate update, CancellationToken cancellationToken = default) { TrackerUpdates.Add(update); return Task.CompletedTask; }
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

    private sealed class InMemoryConfigRepo(List<WorkflowConfiguration> items) : IWorkflowConfigurationRepository
    {
        public Task<IReadOnlyList<WorkflowConfiguration>> ListActiveAsync(string? category = null, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<WorkflowConfiguration>>(items);
        public Task<WorkflowConfiguration?> GetByKeyAsync(string category, string configKey, CancellationToken cancellationToken = default) => Task.FromResult(items.FirstOrDefault(c => c.Category == category && c.ConfigKey == configKey));
        public Task UpsertAsync(WorkflowConfiguration configuration, CancellationToken cancellationToken = default) => Task.CompletedTask;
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
