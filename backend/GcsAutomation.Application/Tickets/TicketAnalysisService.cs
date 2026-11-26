namespace GcsAutomation.Application.Tickets;

using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.Common.Models;
using GcsAutomation.Application.Customers;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Tickets;
using GcsAutomation.Domain.UpdateJobs;

public interface ITicketAnalysisService
{
    Task<Result<TicketAnalysisSummaryDto>> AnalyzeTicketsAsync(
        Guid updateJobId,
        CancellationToken cancellationToken = default);

    Task<Result<TicketAnalysisSummaryDto>> GetExtractedFieldsAsync(
        Guid updateJobId,
        CancellationToken cancellationToken = default);

    Task<Result<TicketAnalysisSummaryDto>> ConfirmAndApplyClassificationAsync(
        Guid updateJobId,
        ConfirmTicketAnalysisRequest request,
        CancellationToken cancellationToken = default);
}

public sealed class TicketAnalysisService : ITicketAnalysisService
{
    private readonly IUpdateJobRepository _jobRepo;
    private readonly IDocumentRepository _docRepo;
    private readonly IDocumentStorageService _storage;
    private readonly IEnumerable<ITicketDocumentParser> _parsers;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditService _audit;
    private readonly IWorkflowNotificationPublisher _notifications;
    private readonly IUnitOfWork _unitOfWork;

    public TicketAnalysisService(
        IUpdateJobRepository jobRepo,
        IDocumentRepository docRepo,
        IDocumentStorageService storage,
        IEnumerable<ITicketDocumentParser> parsers,
        ICurrentUserService currentUser,
        IAuditService audit,
        IWorkflowNotificationPublisher notifications,
        IUnitOfWork unitOfWork)
    {
        _jobRepo = jobRepo;
        _docRepo = docRepo;
        _storage = storage;
        _parsers = parsers;
        _currentUser = currentUser;
        _audit = audit;
        _notifications = notifications;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<TicketAnalysisSummaryDto>> AnalyzeTicketsAsync(
        Guid updateJobId,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<TicketAnalysisSummaryDto>.Failure("Update job not found.");
        }

        var tickets = await _docRepo.GetTicketsForJobAsync(updateJobId, cancellationToken);
        if (tickets.Count == 0)
        {
            return Result<TicketAnalysisSummaryDto>.Failure("Upload at least one ticket document before running analysis.");
        }

        var actor = string.IsNullOrWhiteSpace(_currentUser.UserName) ? "system" : _currentUser.UserName;
        var allSnippets = new List<(TicketDocument Doc, ParsedTicketSnippet Snippet)>();
        var unreadableDocs = new List<(TicketDocument Doc, string Reason)>();

        foreach (var doc in tickets)
        {
            var parser = _parsers.FirstOrDefault(p => p.CanParse(doc.FileExtension));
            if (parser is null)
            {
                unreadableDocs.Add((doc, $"No parser configured for extension {doc.FileExtension}. Manual review required."));
                continue;
            }

            await using var stream = await _storage.OpenReadAsync(doc.StoredRelativePath, cancellationToken);
            var parseResult = await parser.ParseAsync(stream, doc.OriginalFileName, cancellationToken);

            if (!parseResult.IsReadable)
            {
                unreadableDocs.Add((doc, parseResult.UnreadableReason ?? "Document requires manual visual inspection."));
            }

            foreach (var snippet in parseResult.ExtractedSnippets)
            {
                allSnippets.Add((doc, snippet));
            }
        }

        var generatedFields = new List<ExtractedTicketField>();
        var groupedByField = allSnippets.GroupBy(x => x.Snippet.FieldName, StringComparer.OrdinalIgnoreCase);

        foreach (var group in groupedByField)
        {
            var distinctValues = group
                .Select(x => x.Snippet.Value?.Trim())
                .Where(v => !string.IsNullOrWhiteSpace(v))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var hasConflict = distinctValues.Count > 1;
            foreach (var entry in group)
            {
                generatedFields.Add(new ExtractedTicketField
                {
                    UpdateJobId = updateJobId,
                    SourceTicketDocumentId = entry.Doc.Id,
                    FieldName = entry.Snippet.FieldName,
                    ExtractedValue = entry.Snippet.Value,
                    SourceEvidenceSnippet = entry.Snippet.EvidenceSnippet,
                    SourcePageOrLocation = $"{entry.Doc.OriginalFileName} ({entry.Snippet.Location})",
                    HasConflict = hasConflict,
                    RequiresReview = hasConflict || entry.Snippet.RequiresManualReview || string.IsNullOrWhiteSpace(entry.Snippet.Value),
                    IsConfirmed = false,
                    CreatedBy = actor
                });
            }
        }

        foreach (var (doc, reason) in unreadableDocs)
        {
            generatedFields.Add(new ExtractedTicketField
            {
                UpdateJobId = updateJobId,
                SourceTicketDocumentId = doc.Id,
                FieldName = "DocumentInspectionRequired",
                ExtractedValue = null,
                SourceEvidenceSnippet = reason,
                SourcePageOrLocation = doc.OriginalFileName,
                HasConflict = false,
                RequiresReview = true,
                IsConfirmed = false,
                CreatedBy = actor
            });
        }

        await _docRepo.ReplaceExtractedFieldsAsync(updateJobId, generatedFields, cancellationToken);

        var anyConflictOrReview = generatedFields.Any(f => f.HasConflict || f.RequiresReview);
        var nextStatus = anyConflictOrReview ? JobStatus.PausedTicketConflict : JobStatus.TicketAnalyzed;
        if (JobStateMachine.CanTransition(job.Status, nextStatus))
        {
            job.Status = nextStatus;
            job.StatusReason = anyConflictOrReview
                ? "Ticket extraction found conflicts or fields requiring employee review."
                : "Ticket fields extracted; awaiting employee confirmation.";
            job.ModifiedBy = actor;
            job.ModifiedAtUtc = DateTimeOffset.UtcNow;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _audit.RecordAsync(
            updateJobId,
            "TicketAnalyzed",
            nameof(UpdateJob),
            updateJobId.ToString(),
            $"Analyzed {tickets.Count} ticket document(s): {generatedFields.Count} field(s), {generatedFields.Count(f => f.HasConflict)} conflict entry(ies).",
            cancellationToken: cancellationToken);

        return Result<TicketAnalysisSummaryDto>.Success(BuildSummary(job, generatedFields, tickets));
    }

    public async Task<Result<TicketAnalysisSummaryDto>> GetExtractedFieldsAsync(
        Guid updateJobId,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<TicketAnalysisSummaryDto>.Failure("Update job not found.");
        }

        var tickets = await _docRepo.GetTicketsForJobAsync(updateJobId, cancellationToken);
        var fields = await _docRepo.GetExtractedFieldsAsync(updateJobId, cancellationToken);
        return Result<TicketAnalysisSummaryDto>.Success(BuildSummary(job, fields, tickets));
    }

    public async Task<Result<TicketAnalysisSummaryDto>> ConfirmAndApplyClassificationAsync(
        Guid updateJobId,
        ConfirmTicketAnalysisRequest request,
        CancellationToken cancellationToken = default)
    {
        var job = await _jobRepo.GetByIdAsync(updateJobId, cancellationToken);
        if (job is null)
        {
            return Result<TicketAnalysisSummaryDto>.Failure("Update job not found.");
        }

        if (!Enum.TryParse<CustomerClassification>(request.CustomerClassification, ignoreCase: true, out var classification))
        {
            classification = CustomerClassification.Unknown;
        }

        var actor = string.IsNullOrWhiteSpace(_currentUser.UserName) ? "system" : _currentUser.UserName;
        var fields = await _docRepo.GetExtractedFieldsAsync(updateJobId, cancellationToken);
        var confirmationMap = request.Confirmations.ToDictionary(c => c.FieldId, c => c.ConfirmedValue);

        foreach (var field in fields)
        {
            if (confirmationMap.TryGetValue(field.Id, out var confirmedValue))
            {
                field.ConfirmedValue = confirmedValue;
                field.IsConfirmed = true;
                field.HasConflict = false;
                field.RequiresReview = false;
                field.ConfirmedBy = actor;
                field.ConfirmedAtUtc = DateTimeOffset.UtcNow;
                field.ModifiedBy = actor;
                field.ModifiedAtUtc = DateTimeOffset.UtcNow;
            }
        }

        var unresolvedConflicts = fields.Count(f => (f.HasConflict || f.RequiresReview) && !f.IsConfirmed);
        if (unresolvedConflicts > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<TicketAnalysisSummaryDto>.Failure(
                $"Cannot proceed: {unresolvedConflicts} field(s) still have unresolved conflicts or require manual review.");
        }

        job.CustomerClassification = classification;
        if (JobStateMachine.CanTransition(job.Status, JobStatus.TicketAnalyzed))
        {
            job.Status = JobStatus.TicketAnalyzed;
        }

        var gate = CustomerClassificationPolicy.Evaluate(classification, isEmployeeVerified: true);
        if (JobStateMachine.CanTransition(job.Status, gate.ResultingStatus))
        {
            job.Status = gate.ResultingStatus;
        }
        job.StatusReason = gate.GuidanceMessage;
        job.ModifiedBy = actor;
        job.ModifiedAtUtc = DateTimeOffset.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _audit.RecordAsync(
            updateJobId,
            "TicketConfirmedAndClassificationEvaluated",
            nameof(UpdateJob),
            updateJobId.ToString(),
            $"Ticket confirmed; classification '{classification}' routed job to {job.Status}.",
            cancellationToken: cancellationToken);

        await _notifications.PublishJobUpdateAsync(
            new WorkflowNotificationDto(
                updateJobId,
                job.JobReferenceNumber,
                "ClassificationEvaluated",
                job.Status.ToString(),
                gate.GuidanceMessage,
                !gate.CanProceedToStudioConnection,
                DateTimeOffset.UtcNow),
            cancellationToken);

        var tickets = await _docRepo.GetTicketsForJobAsync(updateJobId, cancellationToken);
        return Result<TicketAnalysisSummaryDto>.Success(BuildSummary(job, fields, tickets));
    }

    private static TicketAnalysisSummaryDto BuildSummary(
        UpdateJob job,
        IReadOnlyList<ExtractedTicketField> fields,
        IReadOnlyList<TicketDocument> tickets)
    {
        var ticketNames = tickets.ToDictionary(t => t.Id, t => t.OriginalFileName);
        var dtos = fields.Select(f => new ExtractedTicketFieldDto(
            f.Id,
            f.UpdateJobId,
            f.SourceTicketDocumentId,
            f.SourceTicketDocumentId.HasValue && ticketNames.TryGetValue(f.SourceTicketDocumentId.Value, out var name) ? name : null,
            f.FieldName,
            f.ExtractedValue,
            f.ConfirmedValue,
            f.SourceEvidenceSnippet,
            f.SourcePageOrLocation,
            f.HasConflict,
            f.RequiresReview,
            f.IsConfirmed,
            f.ConfirmedBy,
            f.ConfirmedAtUtc)).ToList();

        return new TicketAnalysisSummaryDto(
            job.Id,
            job.Status.ToString(),
            dtos.Count,
            dtos.Count(d => d.HasConflict),
            dtos.Count(d => d.RequiresReview && !d.IsConfirmed),
            dtos);
    }
}
