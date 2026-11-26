namespace GcsAutomation.IntegrationTests;

using System.Text.Encodings.Web;
using ClosedXML.Excel;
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
using GcsAutomation.Infrastructure.Excel;
using GcsAutomation.Infrastructure.Persistence;
using GcsAutomation.Infrastructure.Security;
using GcsAutomation.Infrastructure.Storage;
using GcsAutomation.WebApi.Controllers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

public sealed class Phase10EnterpriseTests
{
    [Fact]
    public async Task MalwareScanner_And_CompanyAuth_FailClosed_In_Production_When_Unconfigured()
    {
        var prodConfig = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Storage:MalwareScannerEndpoint"] = "<COMPANY_MALWARE_SCANNER_ENDPOINT>",
                ["Storage:RequireMalwareScanner"] = "true"
            })
            .Build();

        var prodEnv = new StubHostEnvironment { EnvironmentName = Environments.Production };
        var scanner = new ConfiguredMalwareScanner(prodConfig, prodEnv);
        await using var sample = new MemoryStream(new byte[] { 0x50, 0x4B, 0x03, 0x04 });

        var scanOutcome = await scanner.ScanAsync(sample, "tracker.xlsx");
        Assert.Equal(DocumentScanStatus.ScanUnavailable, scanOutcome);

        var optionsMonitor = new StaticOptionsMonitor<CompanyAuthOptions>(new CompanyAuthOptions
        {
            AllowDevelopmentHeaderAuth = false
        });
        var handler = new CompanyAuthenticationHandler(optionsMonitor, NullLoggerFactory.Instance, UrlEncoder.Default);
        var httpContext = new DefaultHttpContext();
        await handler.InitializeAsync(
            new AuthenticationScheme(CompanyAuthenticationHandler.SchemeName, null, typeof(CompanyAuthenticationHandler)),
            httpContext);

        var authResult = await handler.AuthenticateAsync();
        Assert.False(authResult.Succeeded);
        Assert.True(authResult.None);
    }

    [Fact]
    public async Task HealthController_Reports_Healthy_And_Ready_Degraded_Safely_Without_Leaking_ConnectionStrings()
    {
        var dbOptions = new DbContextOptionsBuilder<GcsDbContext>()
            .UseSqlServer("Server=localhost;Database=Missing;Password=TopSecretPassword123!;")
            .Options;

        await using var db = new GcsDbContext(dbOptions);
        var controller = new HealthController(db);

        var live = Assert.IsType<OkObjectResult>(controller.Get());
        Assert.NotNull(live.Value);

        var ready = Assert.IsType<ObjectResult>(await controller.Ready(CancellationToken.None));
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, ready.StatusCode);
        var serialized = System.Text.Json.JsonSerializer.Serialize(ready.Value);
        Assert.DoesNotContain("TopSecretPassword123!", serialized, StringComparison.Ordinal);
        Assert.Contains("runtimeEosRiskAcknowledged", serialized, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Workbook_Chain_Preserves_Hidden_Sheets_Formulas_Validations_And_Immutable_Original()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "gcs_phase10_wb_" + Guid.NewGuid().ToString("N"));
        try
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Storage:ImmutableUploadsRoot"] = tempRoot })
                .Build();

            var storage = new LocalImmutableDocumentStorageService(config);
            var workbookService = new ClosedXmlTrackerWorkbookService(storage);
            var jobId = Guid.NewGuid();

            using var inputMs = new MemoryStream();
            using (var wb = new XLWorkbook())
            {
                var lists = wb.Worksheets.Add("_lists");
                lists.Visibility = XLWorksheetVisibility.VeryHidden;
                lists.Cell("A1").Value = "Complete";
                lists.Cell("A2").Value = "Not Processed";

                var tracker = wb.Worksheets.Add("Tracker");
                tracker.Cell("A1").Value = "Region";
                tracker.Cell("B1").Value = "Backup";
                tracker.Cell("C1").Value = "Subformat";
                tracker.Cell("D1").Value = "RuleGroup";
                tracker.Cell("A2").Value = "EU";
                tracker.Cell("A3").Value = "Japan";
                tracker.Cell("C3").Value = "NOT_PROCESSED — EXPLICIT JAPAN INSTRUCTION REQUIRED";
                tracker.Cell("E1").Value = "CompletedCount";
                tracker.Cell("E2").FormulaA1 = "COUNTA(B2:D2)";
                tracker.Range("B2:D2").CreateDataValidation().List(lists.Range("A1:A2"));

                wb.SaveAs(inputMs);
            }

            var storedOriginal = await storage.SaveImmutableOriginalAsync(jobId, UploadCategory.TrackerTemplate, "CustomerTracker.xlsx", inputMs);
            var workingRel = await storage.CreateWorkingCopyAsync(jobId, storedOriginal.RelativePath, "CustomerTracker.xlsx");

            await workbookService.UpdateRegionRowCellAsync(workingRel, "Tracker", "A", "EU", "B", "Old_GHS_26/11/26");
            await workbookService.UpdateRegionRowCellAsync(workingRel, "Tracker", "A", "EU", "C", "Complete");
            await workbookService.UpdateRegionRowCellAsync(workingRel, "Tracker", "A", "EU", "D", "Complete");

            var completedRel = await storage.FinalizeCompletedCopyAsync(jobId, workingRel, "CustomerTracker.xlsx");

            await using (var origStream = await storage.OpenReadAsync(storedOriginal.RelativePath))
            using (var origWb = new XLWorkbook(origStream))
            {
                Assert.True(string.IsNullOrWhiteSpace(origWb.Worksheet("Tracker").Cell("B2").GetString()));
            }

            await using (var finalStream = await storage.OpenReadAsync(completedRel))
            using (var finalWb = new XLWorkbook(finalStream))
            {
                Assert.Equal(XLWorksheetVisibility.VeryHidden, finalWb.Worksheet("_lists").Visibility);
                var tracker = finalWb.Worksheet("Tracker");
                Assert.Equal("Old_GHS_26/11/26", tracker.Cell("B2").GetString());
                Assert.Equal("Complete", tracker.Cell("C2").GetString());
                Assert.Equal("Complete", tracker.Cell("D2").GetString());
                Assert.True(tracker.Cell("E2").HasFormula);
                Assert.Equal("COUNTA(B2:D2)", tracker.Cell("E2").FormulaA1);
                Assert.Equal("NOT_PROCESSED — EXPLICIT JAPAN INSTRUCTION REQUIRED", tracker.Cell("C3").GetString());
                Assert.NotEmpty(tracker.DataValidations);
            }
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                foreach (var f in Directory.EnumerateFiles(tempRoot, "*", SearchOption.AllDirectories))
                {
                    File.SetAttributes(f, FileAttributes.Normal);
                }
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    [Fact]
    public async Task Disconnect_Recovery_And_Idempotency_Prevent_Blind_Duplicate_Mutation()
    {
        var jobId = Guid.NewGuid();
        var job = new UpdateJob { Id = jobId, JobReferenceNumber = "GCS-P10-REC", Status = JobStatus.SubformatResyncRunning };

        var preCheckRepo = new MemPreCheckRepo([
            new RegionDiscovery { UpdateJobId = jobId, RegionCodeOrName = "EU", Category = RegionCategory.Geographical, IsIncludedInStandardResync = true }
        ]);
        var subRepo = new MemSubformatRepo();
        var approvalRepo = new MemApprovalRepo();
        var approvalService = new ApprovalService(approvalRepo, new StubUser(), new StubAudit(), new StubRedactor(), new StubUow());

        var service = new SubformatResyncService(
            new SingleJobRepo(job), preCheckRepo, subRepo, new StubBackupRepo(), new StubDocRepo(),
            new StubTrackerService(), new EmptyConfigRepo(), approvalService, new StubUser(),
            new StubAudit(), new StubNotifications(), new StubUow());

        var init = await service.InitializeQueueAsync(jobId, new InitializeSubformatQueueRequest([]));
        Assert.True(init.Succeeded);

        var supp = await service.InspectItemAsync(jobId, new InspectSubformatItemRequest("EU", SubformatItemType.Supplement, "Supplement", true, "Import"));
        Assert.True(supp.Succeeded);

        // Simulate disconnect during execution -> must block and flag reconciliation
        var interrupted = await service.RecordImportOutcomeAsync(
            jobId,
            new RecordSubformatImportOutcomeRequest(supp.Value!.Id, null, "Interrupted", "Unknown", IsDisconnectedOrInterrupted: true, ErrorDetails: "Playwright target closed"));
        Assert.False(interrupted.Succeeded);
        Assert.Equal(JobStatus.Blocked, job.Status);
        Assert.Single(subRepo.Attempts, a => a.RequiresReconciliation);

        // Once reconciled & verified complete, subsequent replay must be rejected by idempotency key
        var completed = await service.RecordImportOutcomeAsync(
            jobId,
            new RecordSubformatImportOutcomeRequest(supp.Value.Id, null, "Complete", "No Change"));
        Assert.True(completed.Succeeded);

        var replay = await service.RecordImportOutcomeAsync(
            jobId,
            new RecordSubformatImportOutcomeRequest(supp.Value.Id, null, "Complete", "No Change"));
        Assert.False(replay.Succeeded);
        Assert.Contains("Duplicate import prevented", replay.Error);
    }

    private sealed class StubHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Production;
        public string ApplicationName { get; set; } = "GcsAutomation.WebApi";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class StaticOptionsMonitor<T>(T currentValue) : IOptionsMonitor<T>
    {
        public T CurrentValue => currentValue;
        public T Get(string? name) => currentValue;
        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }

    private sealed class SingleJobRepo(UpdateJob job) : IUpdateJobRepository
    {
        public Task<UpdateJob?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(id == job.Id ? job : null);
        public Task<IReadOnlyList<UpdateJob>> ListRecentAsync(int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<UpdateJob>>([job]);
        public Task<bool> HasActiveJobForEnvironmentAsync(Guid customerEnvironmentId, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task AddAsync(UpdateJob j, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class MemPreCheckRepo(List<RegionDiscovery> regions) : IPreCheckRepository
    {
        public Task ReplacePreCheckDataAsync(Guid updateJobId, StudioVersionCheck versionCheck, ChemAdvisorCheck chemAdvisorCheck, IEnumerable<RegionDiscovery> r, IEnumerable<PreCheckResult> results, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<StudioVersionCheck?> GetLatestVersionCheckAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<StudioVersionCheck?>(null);
        public Task<ChemAdvisorCheck?> GetLatestChemAdvisorCheckAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<ChemAdvisorCheck?>(null);
        public Task<IReadOnlyList<RegionDiscovery>> GetRegionDiscoveriesAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<RegionDiscovery>>(regions);
        public Task<IReadOnlyList<PreCheckResult>> GetPreCheckResultsAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<PreCheckResult>>([]);
    }

    private sealed class MemSubformatRepo : ISubformatResyncRepository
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

    private sealed class MemApprovalRepo : IApprovalRepository
    {
        private readonly List<WorkflowApproval> _items = [];
        public Task<WorkflowApproval?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(_items.FirstOrDefault(x => x.Id == id));
        public Task<IReadOnlyList<WorkflowApproval>> ListPendingForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<WorkflowApproval>>(_items.Where(x => x.UpdateJobId == updateJobId && x.Decision == ApprovalDecision.Pending).ToList());
        public Task<IReadOnlyList<WorkflowApproval>> ListAllPendingAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<WorkflowApproval>>(_items.Where(x => x.Decision == ApprovalDecision.Pending).ToList());
        public Task<IReadOnlyList<WorkflowApproval>> ListHistoryAsync(Guid? updateJobId = null, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<WorkflowApproval>>(_items);
        public Task AddAsync(WorkflowApproval approval, CancellationToken cancellationToken = default) { _items.Add(approval); return Task.CompletedTask; }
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

    private sealed class StubUser : ICurrentUserService { public string IdentityId => "op1"; public string UserName => "operator@internal"; public IReadOnlyCollection<string> Roles => ["Operator"]; public bool IsAuthenticated => true; }
    private sealed class StubAudit : IAuditService { public Task RecordAsync(Guid? updateJobId, string eventType, string entityName, string? entityId, string summary, string? metadataJson = null, CancellationToken cancellationToken = default) => Task.CompletedTask; }
    private sealed class StubRedactor : ISecretRedactor { public string Redact(string? input) => input ?? string.Empty; }
    private sealed class StubNotifications : IWorkflowNotificationPublisher { public Task PublishJobUpdateAsync(WorkflowNotificationDto notification, CancellationToken cancellationToken = default) => Task.CompletedTask; }
    private sealed class StubUow : IUnitOfWork { public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1); }
}
