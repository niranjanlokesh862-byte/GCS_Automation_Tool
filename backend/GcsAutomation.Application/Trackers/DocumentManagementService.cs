namespace GcsAutomation.Application.Trackers;

using System.Text.Json;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.Common.Models;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Regions;
using GcsAutomation.Domain.Tickets;
using GcsAutomation.Domain.Trackers;
using GcsAutomation.Domain.UpdateJobs;

public sealed record UploadedDocumentSummaryDto(
    Guid Id,
    string Category,
    string FileName,
    long FileSizeBytes,
    string Sha256Hash,
    string ScanStatus,
    bool IsOriginalImmutable,
    DateTimeOffset UploadedAtUtc);

public sealed record JobDocumentsOverviewDto(
    Guid UpdateJobId,
    IReadOnlyList<UploadedDocumentSummaryDto> Tickets,
    UploadedDocumentSummaryDto? Tracker,
    UploadedDocumentSummaryDto? RegionInstruction,
    TrackerWorkbookSchemaDto? TrackerSchema);

public interface IDocumentManagementService
{
    Task<Result<UploadedDocumentSummaryDto>> UploadTicketAsync(
        Guid updateJobId,
        Stream content,
        string fileName,
        string contentType,
        long length,
        CancellationToken cancellationToken = default);

    Task<Result<TrackerWorkbookSchemaDto>> UploadTrackerAsync(
        Guid updateJobId,
        Stream content,
        string fileName,
        string contentType,
        long length,
        CancellationToken cancellationToken = default);

    Task<Result<UploadedDocumentSummaryDto>> UploadRegionInstructionAsync(
        Guid updateJobId,
        Stream content,
        string fileName,
        string contentType,
        long length,
        CancellationToken cancellationToken = default);

    Task<Result<JobDocumentsOverviewDto>> GetJobDocumentsAsync(
        Guid updateJobId,
        CancellationToken cancellationToken = default);

    Task<Result<WorksheetPreviewDto>> PreviewTrackerWorksheetAsync(
        Guid updateJobId,
        string? worksheetName = null,
        int maxRows = 100,
        CancellationToken cancellationToken = default);

    Task<Result<(Stream Content, string FileName)>> DownloadTrackerFileAsync(
        Guid updateJobId,
        bool originalCopy,
        CancellationToken cancellationToken = default);
}

public sealed class DocumentManagementService : IDocumentManagementService
{
    private readonly IUpdateJobRepository _jobRepo;
    private readonly IDocumentRepository _docRepo;
    private readonly IFileSecurityValidator _validator;
    private readonly IMalwareScanner _malwareScanner;
    private readonly IDocumentStorageService _storage;
    private readonly ITrackerWorkbookService _trackerService;
    private readonly IRegionInstructionParser _regionParser;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;
    private readonly IWorkflowNotificationPublisher _notifications;
    private readonly IUnitOfWork _unitOfWork;

    public DocumentManagementService(
        IUpdateJobRepository jobRepo,
        IDocumentRepository docRepo,
        IFileSecurityValidator validator,
        IMalwareScanner malwareScanner,
        IDocumentStorageService storage,
        ITrackerWorkbookService trackerService,
        IRegionInstructionParser regionParser,
        ICurrentUserService currentUser,
        IAuditService audit,
        IWorkflowNotificationPublisher notifications,
        IUnitOfWork unitOfWork)
    {
        _jobRepo = jobRepo;
        _docRepo = docRepo;
        _validator = validator;
        _malwareScanner = malwareScanner;
        _storage = storage;
        _trackerService = trackerService;
        _regionParser = regionParser;
        _currentUser = currentUser;
        _audit = audit;
        _notifications = notifications;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<UploadedDocumentSummaryDto>> UploadTicketAsync(
        Guid updateJobId,
        Stream content,
        string fileName,
        string contentType,
        long length,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<UploadedDocumentSummaryDto>.Failure("Update job not found.");
        }

        var validation = await _validator.ValidateAsync(content, fileName, contentType, length, UploadCategory.Ticket, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<UploadedDocumentSummaryDto>.Failure(validation.ErrorMessage ?? "Invalid ticket file.");
        }

        content.Position = 0;
        var scanStatus = await _malwareScanner.ScanAsync(content, fileName, cancellationToken);
        if (scanStatus == DocumentScanStatus.Quarantined)
        {
            return Result<UploadedDocumentSummaryDto>.Failure("Upload rejected by malware scanner.");
        }

        content.Position = 0;
        var stored = await _storage.SaveImmutableOriginalAsync(updateJobId, UploadCategory.Ticket, fileName, content, cancellationToken);
        var actor = GetActor();

        var doc = new TicketDocument
        {
            UpdateJobId = updateJobId,
            OriginalFileName = Path.GetFileName(fileName),
            StoredRelativePath = stored.RelativePath,
            ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType,
            FileExtension = validation.NormalizedExtension,
            FileSizeBytes = stored.FileSizeBytes,
            Sha256Hash = stored.Sha256Hash,
            ScanStatus = scanStatus,
            IsImmutable = true,
            CreatedBy = actor
        };

        await _docRepo.AddTicketDocumentAsync(doc, cancellationToken);
        MarkDocumentsUploadedIfDraft(job, actor);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _audit.RecordAsync(
            updateJobId,
            "TicketUploaded",
            nameof(TicketDocument),
            doc.Id.ToString(),
            $"Uploaded immutable ticket '{doc.OriginalFileName}' (SHA256: {doc.Sha256Hash[..12]}...).",
            cancellationToken: cancellationToken);

        return Result<UploadedDocumentSummaryDto>.Success(new UploadedDocumentSummaryDto(
            doc.Id, "Ticket", doc.OriginalFileName, doc.FileSizeBytes, doc.Sha256Hash, doc.ScanStatus.ToString(), doc.IsImmutable, doc.CreatedAtUtc));
    }

    public async Task<Result<TrackerWorkbookSchemaDto>> UploadTrackerAsync(
        Guid updateJobId,
        Stream content,
        string fileName,
        string contentType,
        long length,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<TrackerWorkbookSchemaDto>.Failure("Update job not found.");
        }

        var validation = await _validator.ValidateAsync(content, fileName, contentType, length, UploadCategory.TrackerTemplate, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<TrackerWorkbookSchemaDto>.Failure(validation.ErrorMessage ?? "Invalid Excel tracker file.");
        }

        content.Position = 0;
        var scanStatus = await _malwareScanner.ScanAsync(content, fileName, cancellationToken);
        if (scanStatus == DocumentScanStatus.Quarantined)
        {
            return Result<TrackerWorkbookSchemaDto>.Failure("Upload rejected by malware scanner.");
        }

        content.Position = 0;
        var schema = await _trackerService.DiscoverSchemaAsync(content, Path.GetFileName(fileName), cancellationToken);

        content.Position = 0;
        var stored = await _storage.SaveImmutableOriginalAsync(updateJobId, UploadCategory.TrackerTemplate, fileName, content, cancellationToken);
        var workingCopyPath = await _storage.CreateWorkingCopyAsync(updateJobId, stored.RelativePath, Path.GetFileName(fileName), cancellationToken);

        var actor = GetActor();
        var trackerDoc = new TrackerDocument
        {
            UpdateJobId = updateJobId,
            OriginalFileName = Path.GetFileName(fileName),
            OriginalStoredPath = stored.RelativePath,
            WorkingCopyPath = workingCopyPath,
            FileSizeBytes = stored.FileSizeBytes,
            OriginalSha256Hash = stored.Sha256Hash,
            ScanStatus = scanStatus,
            DiscoveredSchemaJson = JsonSerializer.Serialize(schema),
            IsOriginalImmutable = true,
            CreatedBy = actor
        };

        await _docRepo.AddTrackerDocumentAsync(trackerDoc, cancellationToken);
        MarkDocumentsUploadedIfDraft(job, actor);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _audit.RecordAsync(
            updateJobId,
            "TrackerUploaded",
            nameof(TrackerDocument),
            trackerDoc.Id.ToString(),
            $"Uploaded Excel tracker '{trackerDoc.OriginalFileName}' with {schema.WorksheetCount} worksheets.",
            cancellationToken: cancellationToken);

        await _notifications.PublishJobUpdateAsync(
            new WorkflowNotificationDto(
                updateJobId,
                job.JobReferenceNumber,
                "TrackerUploaded",
                job.Status.ToString(),
                $"Excel tracker '{trackerDoc.OriginalFileName}' uploaded ({schema.WorksheetCount} worksheets discovered).",
                false,
                DateTimeOffset.UtcNow),
            cancellationToken);

        return Result<TrackerWorkbookSchemaDto>.Success(schema);
    }

    public async Task<Result<UploadedDocumentSummaryDto>> UploadRegionInstructionAsync(
        Guid updateJobId,
        Stream content,
        string fileName,
        string contentType,
        long length,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<UploadedDocumentSummaryDto>.Failure("Update job not found.");
        }

        var validation = await _validator.ValidateAsync(content, fileName, contentType, length, UploadCategory.RegionInstruction, cancellationToken);
        if (!validation.IsValid)
        {
            return Result<UploadedDocumentSummaryDto>.Failure(validation.ErrorMessage ?? "Invalid Region Instruction Excel file.");
        }

        content.Position = 0;
        var scanStatus = await _malwareScanner.ScanAsync(content, fileName, cancellationToken);
        if (scanStatus == DocumentScanStatus.Quarantined)
        {
            return Result<UploadedDocumentSummaryDto>.Failure("Upload rejected by malware scanner.");
        }

        content.Position = 0;
        var parsedJson = await _regionParser.ParseSummaryJsonAsync(content, Path.GetFileName(fileName), cancellationToken);

        content.Position = 0;
        var stored = await _storage.SaveImmutableOriginalAsync(updateJobId, UploadCategory.RegionInstruction, fileName, content, cancellationToken);
        var actor = GetActor();

        var doc = new RegionInstructionDocument
        {
            UpdateJobId = updateJobId,
            OriginalFileName = Path.GetFileName(fileName),
            StoredRelativePath = stored.RelativePath,
            FileSizeBytes = stored.FileSizeBytes,
            Sha256Hash = stored.Sha256Hash,
            ScanStatus = scanStatus,
            ParsedInstructionsJson = parsedJson,
            IsImmutable = true,
            CreatedBy = actor
        };

        await _docRepo.AddRegionInstructionDocumentAsync(doc, cancellationToken);
        MarkDocumentsUploadedIfDraft(job, actor);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _audit.RecordAsync(
            updateJobId,
            "RegionInstructionUploaded",
            nameof(RegionInstructionDocument),
            doc.Id.ToString(),
            $"Uploaded Region Instruction workbook '{doc.OriginalFileName}'. Note: Studio remains source of truth.",
            cancellationToken: cancellationToken);

        return Result<UploadedDocumentSummaryDto>.Success(new UploadedDocumentSummaryDto(
            doc.Id, "RegionInstruction", doc.OriginalFileName, doc.FileSizeBytes, doc.Sha256Hash, doc.ScanStatus.ToString(), doc.IsImmutable, doc.CreatedAtUtc));
    }

    public async Task<Result<JobDocumentsOverviewDto>> GetJobDocumentsAsync(
        Guid updateJobId,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<JobDocumentsOverviewDto>.Failure("Update job not found.");
        }

        var tickets = await _docRepo.GetTicketsForJobAsync(updateJobId, cancellationToken);
        var tracker = await _docRepo.GetLatestTrackerForJobAsync(updateJobId, cancellationToken);
        var regionDoc = await _docRepo.GetLatestRegionInstructionForJobAsync(updateJobId, cancellationToken);

        TrackerWorkbookSchemaDto? schema = null;
        if (tracker is not null && !string.IsNullOrWhiteSpace(tracker.DiscoveredSchemaJson))
        {
            schema = JsonSerializer.Deserialize<TrackerWorkbookSchemaDto>(tracker.DiscoveredSchemaJson);
        }

        return Result<JobDocumentsOverviewDto>.Success(new JobDocumentsOverviewDto(
            updateJobId,
            tickets.Select(t => new UploadedDocumentSummaryDto(
                t.Id, "Ticket", t.OriginalFileName, t.FileSizeBytes, t.Sha256Hash, t.ScanStatus.ToString(), t.IsImmutable, t.CreatedAtUtc)).ToList(),
            tracker is null ? null : new UploadedDocumentSummaryDto(
                tracker.Id, "Tracker", tracker.OriginalFileName, tracker.FileSizeBytes, tracker.OriginalSha256Hash, tracker.ScanStatus.ToString(), tracker.IsOriginalImmutable, tracker.CreatedAtUtc),
            regionDoc is null ? null : new UploadedDocumentSummaryDto(
                regionDoc.Id, "RegionInstruction", regionDoc.OriginalFileName, regionDoc.FileSizeBytes, regionDoc.Sha256Hash, regionDoc.ScanStatus.ToString(), regionDoc.IsImmutable, regionDoc.CreatedAtUtc),
            schema));
    }

    public async Task<Result<WorksheetPreviewDto>> PreviewTrackerWorksheetAsync(
        Guid updateJobId,
        string? worksheetName = null,
        int maxRows = 100,
        CancellationToken cancellationToken = default)
    {
        var tracker = await _docRepo.GetLatestTrackerForJobAsync(updateJobId, cancellationToken);
        if (tracker is null)
        {
            return Result<WorksheetPreviewDto>.Failure("No Excel tracker has been uploaded for this job.");
        }

        var targetPath = tracker.WorkingCopyPath ?? tracker.OriginalStoredPath;
        await using var stream = await _storage.OpenReadAsync(targetPath, cancellationToken);
        var preview = await _trackerService.PreviewWorksheetAsync(stream, worksheetName, Math.Clamp(maxRows, 1, 500), 35, cancellationToken);
        return Result<WorksheetPreviewDto>.Success(preview);
    }

    public async Task<Result<(Stream Content, string FileName)>> DownloadTrackerFileAsync(
        Guid updateJobId,
        bool originalCopy,
        CancellationToken cancellationToken = default)
    {
        var tracker = await _docRepo.GetLatestTrackerForJobAsync(updateJobId, cancellationToken);
        if (tracker is null)
        {
            return Result<(Stream, string)>.Failure("No Excel tracker has been uploaded for this job.");
        }

        var path = originalCopy
            ? tracker.OriginalStoredPath
            : tracker.CompletedCopyPath ?? tracker.WorkingCopyPath ?? tracker.OriginalStoredPath;
        var stream = await _storage.OpenReadAsync(path, cancellationToken);
        var downloadName = originalCopy ? tracker.OriginalFileName : $"Working_{tracker.OriginalFileName}";
        return Result<(Stream, string)>.Success((stream, downloadName));
    }

    private string GetActor() =>
        string.IsNullOrWhiteSpace(_currentUser.UserName) ? "system" : _currentUser.UserName;

    private static void MarkDocumentsUploadedIfDraft(UpdateJob job, string actor)
    {
        if (job.Status == JobStatus.Draft && JobStateMachine.CanTransition(job.Status, JobStatus.DocumentsUploaded))
        {
            job.Status = JobStatus.DocumentsUploaded;
            job.ModifiedBy = actor;
            job.ModifiedAtUtc = DateTimeOffset.UtcNow;
        }
    }
}
