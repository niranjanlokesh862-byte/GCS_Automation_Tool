namespace GcsAutomation.Infrastructure.Persistence.Repositories;

using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Domain.Regions;
using GcsAutomation.Domain.Tickets;
using GcsAutomation.Domain.Trackers;
using Microsoft.EntityFrameworkCore;

public sealed class DocumentRepository : IDocumentRepository
{
    private readonly GcsDbContext _db;

    public DocumentRepository(GcsDbContext db) => _db = db;

    public async Task<IReadOnlyList<TicketDocument>> GetTicketsForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
        await _db.TicketDocuments
            .AsNoTracking()
            .Where(t => t.UpdateJobId == updateJobId)
            .OrderBy(t => t.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public Task<TrackerDocument?> GetLatestTrackerForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
        _db.TrackerDocuments
            .Where(t => t.UpdateJobId == updateJobId)
            .OrderByDescending(t => t.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<RegionInstructionDocument?> GetLatestRegionInstructionForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
        _db.RegionInstructionDocuments
            .AsNoTracking()
            .Where(r => r.UpdateJobId == updateJobId)
            .OrderByDescending(r => r.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    public Task AddTicketDocumentAsync(TicketDocument document, CancellationToken cancellationToken = default) =>
        _db.TicketDocuments.AddAsync(document, cancellationToken).AsTask();

    public Task AddTrackerDocumentAsync(TrackerDocument document, CancellationToken cancellationToken = default) =>
        _db.TrackerDocuments.AddAsync(document, cancellationToken).AsTask();

    public Task AddRegionInstructionDocumentAsync(RegionInstructionDocument document, CancellationToken cancellationToken = default) =>
        _db.RegionInstructionDocuments.AddAsync(document, cancellationToken).AsTask();

    public async Task<IReadOnlyList<ExtractedTicketField>> GetExtractedFieldsAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
        await _db.ExtractedTicketFields
            .Where(f => f.UpdateJobId == updateJobId)
            .OrderBy(f => f.FieldName)
            .ThenBy(f => f.CreatedAtUtc)
            .ToListAsync(cancellationToken);

    public async Task ReplaceExtractedFieldsAsync(
        Guid updateJobId,
        IEnumerable<ExtractedTicketField> fields,
        CancellationToken cancellationToken = default)
    {
        var existing = await _db.ExtractedTicketFields
            .Where(f => f.UpdateJobId == updateJobId)
            .ToListAsync(cancellationToken);

        if (existing.Count > 0)
        {
            _db.ExtractedTicketFields.RemoveRange(existing);
        }

        await _db.ExtractedTicketFields.AddRangeAsync(fields, cancellationToken);
    }
}
