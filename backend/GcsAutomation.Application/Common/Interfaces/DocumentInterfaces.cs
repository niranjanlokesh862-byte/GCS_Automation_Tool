namespace GcsAutomation.Application.Common.Interfaces;

using GcsAutomation.Application.Tickets;
using GcsAutomation.Application.Trackers;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Regions;
using GcsAutomation.Domain.Tickets;
using GcsAutomation.Domain.Trackers;

public enum UploadCategory
{
    Ticket = 1,
    TrackerTemplate = 2,
    RegionInstruction = 3
}

public sealed record FileValidationResult(
    bool IsValid,
    string? ErrorMessage,
    string NormalizedExtension);

public sealed record StoredFileMetadata(
    string RelativePath,
    string Sha256Hash,
    long FileSizeBytes);

public interface IFileSecurityValidator
{
    Task<FileValidationResult> ValidateAsync(
        Stream content,
        string fileName,
        string contentType,
        long length,
        UploadCategory category,
        CancellationToken cancellationToken = default);
}

public interface IMalwareScanner
{
    Task<DocumentScanStatus> ScanAsync(
        Stream content,
        string fileName,
        CancellationToken cancellationToken = default);
}

public interface IDocumentStorageService
{
    Task<StoredFileMetadata> SaveImmutableOriginalAsync(
        Guid updateJobId,
        UploadCategory category,
        string originalFileName,
        Stream content,
        CancellationToken cancellationToken = default);

    Task<string> CreateWorkingCopyAsync(
        Guid updateJobId,
        string originalRelativePath,
        string fileName,
        CancellationToken cancellationToken = default);

    Task<string> FinalizeCompletedCopyAsync(
        Guid updateJobId,
        string workingCopyRelativePath,
        string originalFileName,
        CancellationToken cancellationToken = default);

    Task<Stream> OpenReadAsync(string relativePath, CancellationToken cancellationToken = default);

    string ResolveWorkingCopyAbsolutePath(string relativePath);
}

public interface ITrackerWorkbookService
{
    Task<TrackerWorkbookSchemaDto> DiscoverSchemaAsync(
        Stream workbookStream,
        string fileName,
        CancellationToken cancellationToken = default);

    Task<WorksheetPreviewDto> PreviewWorksheetAsync(
        Stream workbookStream,
        string? worksheetName = null,
        int maxRows = 100,
        int maxColumns = 30,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<(string WorksheetName, string CellAddress, string? PreviousValue, string NewValue)>> UpdateRegionRowCellAsync(
        string workingCopyRelativePath,
        string worksheetName,
        string regionColumnLetter,
        string regionCode,
        string targetColumnLetter,
        string newValue,
        CancellationToken cancellationToken = default);
}

public interface IRegionInstructionParser
{
    Task<string> ParseSummaryJsonAsync(
        Stream workbookStream,
        string fileName,
        CancellationToken cancellationToken = default);
}

public interface ITicketDocumentParser
{
    bool CanParse(string extension);
    Task<TicketParseResult> ParseAsync(
        Stream documentStream,
        string fileName,
        CancellationToken cancellationToken = default);
}

public interface IDocumentRepository
{
    Task<IReadOnlyList<TicketDocument>> GetTicketsForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default);
    Task<TrackerDocument?> GetLatestTrackerForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default);
    Task<RegionInstructionDocument?> GetLatestRegionInstructionForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default);
    Task AddTicketDocumentAsync(TicketDocument document, CancellationToken cancellationToken = default);
    Task AddTrackerDocumentAsync(TrackerDocument document, CancellationToken cancellationToken = default);
    Task AddRegionInstructionDocumentAsync(RegionInstructionDocument document, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ExtractedTicketField>> GetExtractedFieldsAsync(Guid updateJobId, CancellationToken cancellationToken = default);
    Task ReplaceExtractedFieldsAsync(Guid updateJobId, IEnumerable<ExtractedTicketField> fields, CancellationToken cancellationToken = default);
}
