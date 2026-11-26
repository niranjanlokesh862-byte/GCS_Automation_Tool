namespace GcsAutomation.IntegrationTests;

using System.Text;
using ClosedXML.Excel;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.Common.Models;
using GcsAutomation.Application.Tickets;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Customers;
using GcsAutomation.Domain.Regions;
using GcsAutomation.Domain.Tickets;
using GcsAutomation.Domain.Trackers;
using GcsAutomation.Domain.UpdateJobs;
using GcsAutomation.Infrastructure.DocumentParsing;
using GcsAutomation.Infrastructure.Excel;
using GcsAutomation.Infrastructure.Security;
using GcsAutomation.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;

public sealed class Phase2DocumentTests
{
    [Fact]
    public async Task ClosedXmlTrackerService_Discovers_Hidden_Sheets_Formulas_And_Validations()
    {
        using var ms = BuildSampleWorkbookStream();
        var service = new ClosedXmlTrackerWorkbookService();

        var schema = await service.DiscoverSchemaAsync(ms, "sample_tracker.xlsx");

        Assert.Equal(2, schema.WorksheetCount);
        var main = Assert.Single(schema.Worksheets, w => w.Name == "Tracker");
        var hidden = Assert.Single(schema.Worksheets, w => w.Name == "_lists");

        Assert.Equal("Visible", main.Visibility);
        Assert.Equal("Hidden", hidden.Visibility);
        Assert.Equal(1, main.FormulaCount);
        Assert.Single(main.DataValidations);
        Assert.Contains("Jurisdiction", main.Headers);

        ms.Position = 0;
        var preview = await service.PreviewWorksheetAsync(ms, "Tracker");
        Assert.Equal("Tracker", preview.WorksheetName);
        Assert.True(preview.Rows.Count >= 2);
        var formulaCell = preview.Rows.SelectMany(r => r.Cells).FirstOrDefault(c => c.HasFormula);
        Assert.NotNull(formulaCell);
        Assert.Contains("COUNTA", formulaCell!.FormulaText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task FileSecurityValidator_Rejects_Spoofed_Xlsx_And_Accepts_Valid_Signatures()
    {
        var config = new ConfigurationBuilder().Build();
        var validator = new FileSecurityValidator(config);

        await using var spoofed = new MemoryStream(Encoding.UTF8.GetBytes("Not really an excel zip file"));
        var spoofResult = await validator.ValidateAsync(spoofed, "bad.xlsx", "application/octet-stream", spoofed.Length, UploadCategory.TrackerTemplate);
        Assert.False(spoofResult.IsValid);

        await using var validXlsx = BuildSampleWorkbookStream();
        var validResult = await validator.ValidateAsync(validXlsx, "good.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", validXlsx.Length, UploadCategory.TrackerTemplate);
        Assert.True(validResult.IsValid);

        await using var validPng = new MemoryStream([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00]);
        var pngResult = await validator.ValidateAsync(validPng, "ticket_shot.png", "image/png", validPng.Length, UploadCategory.Ticket);
        Assert.True(pngResult.IsValid);
    }

    [Fact]
    public async Task LocalImmutableStorage_Preserves_Original_And_Creates_Working_Copy()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "gcs_test_uploads_" + Guid.NewGuid().ToString("N"));
        try
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Storage:ImmutableUploadsRoot"] = tempRoot
                })
                .Build();

            var storage = new LocalImmutableDocumentStorageService(config);
            var jobId = Guid.NewGuid();
            await using var ms = BuildSampleWorkbookStream();

            var stored = await storage.SaveImmutableOriginalAsync(jobId, UploadCategory.TrackerTemplate, "tracker.xlsx", ms);
            var workingRel = await storage.CreateWorkingCopyAsync(jobId, stored.RelativePath, "tracker.xlsx");

            var absOriginal = Path.Combine(tempRoot, stored.RelativePath);
            var absWorking = Path.Combine(tempRoot, workingRel);

            Assert.True(File.Exists(absOriginal));
            Assert.True(File.Exists(absWorking));
            Assert.True(File.GetAttributes(absOriginal).HasFlag(FileAttributes.ReadOnly));
            Assert.False(File.GetAttributes(absWorking).HasFlag(FileAttributes.ReadOnly));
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

    [Fact]
    public async Task TicketParsers_And_AnalysisService_Detect_Conflicts_And_Route_ManagedServices()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "gcs_test_tickets_" + Guid.NewGuid().ToString("N"));
        try
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Storage:ImmutableUploadsRoot"] = tempRoot
                })
                .Build();

            var storage = new LocalImmutableDocumentStorageService(config);
            var jobId = Guid.NewGuid();
            var job = new UpdateJob
            {
                Id = jobId,
                JobReferenceNumber = "GCS-TEST-001",
                Customer = new Customer { CustomerCode = "CUST1", Name = "Sample Customer" },
                Status = JobStatus.DocumentsUploaded
            };

            await using var docxStream = BuildSampleDocxTicket("Requested Content Version: 2026Q4\nNumber of Regions: 5\nCustomer Type: Managed Services");
            var storedDocx = await storage.SaveImmutableOriginalAsync(jobId, UploadCategory.Ticket, "ticket.docx", docxStream);

            await using var txtStream = new MemoryStream(Encoding.UTF8.GetBytes("Number of Regions: 6\nJapan Requirement: Required"));
            var storedTxt = await storage.SaveImmutableOriginalAsync(jobId, UploadCategory.Ticket, "followup.txt", txtStream);

            await using var pngStream = new MemoryStream([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
            var storedPng = await storage.SaveImmutableOriginalAsync(jobId, UploadCategory.Ticket, "screenshot.png", pngStream);

            var docRepo = new InMemoryDocumentRepo([
                new TicketDocument { Id = Guid.NewGuid(), UpdateJobId = jobId, OriginalFileName = "ticket.docx", StoredRelativePath = storedDocx.RelativePath, FileExtension = ".docx" },
                new TicketDocument { Id = Guid.NewGuid(), UpdateJobId = jobId, OriginalFileName = "followup.txt", StoredRelativePath = storedTxt.RelativePath, FileExtension = ".txt" },
                new TicketDocument { Id = Guid.NewGuid(), UpdateJobId = jobId, OriginalFileName = "screenshot.png", StoredRelativePath = storedPng.RelativePath, FileExtension = ".png" }
            ]);

            var parsers = new ITicketDocumentParser[]
            {
                new DocxTicketParser(),
                new XlsxTicketParser(),
                new TextTicketParser(),
                new PdfTicketParser(),
                new ImageTicketParser()
            };

            var service = new TicketAnalysisService(
                new InMemoryJobRepo(job),
                docRepo,
                storage,
                parsers,
                new StubUser(),
                new StubAudit(),
                new StubNotifications(),
                new StubUow());

            var analyzed = await service.AnalyzeTicketsAsync(jobId);
            Assert.True(analyzed.Succeeded);
            Assert.True(analyzed.Value!.ConflictCount >= 2);
            Assert.Contains(analyzed.Value.Fields, f => f.FieldName == "NumberOfRegions" && f.HasConflict);
            Assert.Contains(analyzed.Value.Fields, f => f.FieldName == "DocumentInspectionRequired" && f.RequiresReview);
            Assert.Equal(nameof(JobStatus.PausedTicketConflict), analyzed.Value.JobStatus);

            var blockedConfirm = await service.ConfirmAndApplyClassificationAsync(
                jobId,
                new ConfirmTicketAnalysisRequest("ManagedServices", []));
            Assert.False(blockedConfirm.Succeeded);

            var allConfirmations = analyzed.Value.Fields
                .Select(f => new FieldConfirmationItem(f.Id, f.ExtractedValue ?? "Reviewed"))
                .ToList();

            var resolved = await service.ConfirmAndApplyClassificationAsync(
                jobId,
                new ConfirmTicketAnalysisRequest("ManagedServices", allConfirmations));

            Assert.True(resolved.Succeeded);
            Assert.Equal(nameof(JobStatus.RoutedToPmTeam), resolved.Value!.JobStatus);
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

    private static MemoryStream BuildSampleWorkbookStream()
    {
        var ms = new MemoryStream();
        using (var wb = new XLWorkbook())
        {
            var tracker = wb.Worksheets.Add("Tracker");
            tracker.Cell("A1").Value = "Jurisdiction";
            tracker.Cell("B1").Value = "Subformat Status";
            tracker.Cell("A2").Value = "EU";
            tracker.Cell("B2").Value = "Pending";
            tracker.Cell("C2").FormulaA1 = "COUNTA(A2:A2)";
            tracker.Range("B2:B5").CreateDataValidation().List("=\"Pending,Complete,Blocked\"");

            var lists = wb.Worksheets.Add("_lists");
            lists.Visibility = XLWorksheetVisibility.Hidden;
            lists.Cell("A1").Value = "Pending";
            lists.Cell("A2").Value = "Complete";

            wb.SaveAs(ms);
        }
        ms.Position = 0;
        return ms;
    }

    private static MemoryStream BuildSampleDocxTicket(string text)
    {
        var ms = new MemoryStream();
        using (var wordDoc = WordprocessingDocument.Create(ms, WordprocessingDocumentType.Document, true))
        {
            var mainPart = wordDoc.AddMainDocumentPart();
            mainPart.Document = new Document(new Body());
            foreach (var line in text.Split('\n'))
            {
                mainPart.Document.Body!.AppendChild(new Paragraph(new Run(new Text(line))));
            }
            mainPart.Document.Save();
        }
        ms.Position = 0;
        return ms;
    }

    private sealed class InMemoryJobRepo(UpdateJob job) : IUpdateJobRepository
    {
        public Task<UpdateJob?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(id == job.Id ? job : null);
        public Task<IReadOnlyList<UpdateJob>> ListRecentAsync(int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<UpdateJob>>([job]);
        public Task<bool> HasActiveJobForEnvironmentAsync(Guid customerEnvironmentId, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);
        public Task AddAsync(UpdateJob j, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryDocumentRepo(List<TicketDocument> tickets) : IDocumentRepository
    {
        private readonly List<ExtractedTicketField> _fields = [];
        public Task<IReadOnlyList<TicketDocument>> GetTicketsForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<TicketDocument>>(tickets);
        public Task<TrackerDocument?> GetLatestTrackerForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
            Task.FromResult<TrackerDocument?>(null);
        public Task<RegionInstructionDocument?> GetLatestRegionInstructionForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
            Task.FromResult<RegionInstructionDocument?>(null);
        public Task AddTicketDocumentAsync(TicketDocument document, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddTrackerDocumentAsync(TrackerDocument document, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task AddRegionInstructionDocumentAsync(RegionInstructionDocument document, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<ExtractedTicketField>> GetExtractedFieldsAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ExtractedTicketField>>(_fields);
        public Task ReplaceExtractedFieldsAsync(Guid updateJobId, IEnumerable<ExtractedTicketField> fields, CancellationToken cancellationToken = default)
        {
            _fields.Clear();
            _fields.AddRange(fields);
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
