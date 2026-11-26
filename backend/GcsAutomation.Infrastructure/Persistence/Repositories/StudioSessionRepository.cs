namespace GcsAutomation.Infrastructure.Persistence.Repositories;

using GcsAutomation.Application.StudioSessions;
using GcsAutomation.Domain.StudioSessions;
using Microsoft.EntityFrameworkCore;

public sealed class StudioSessionRepository : IStudioSessionRepository
{
    private readonly GcsDbContext _db;

    public StudioSessionRepository(GcsDbContext db) => _db = db;

    public Task<StudioSessionMetadata?> GetLatestForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default) =>
        _db.StudioSessions
            .Where(s => s.UpdateJobId == updateJobId)
            .OrderByDescending(s => s.StartedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    public Task AddAsync(StudioSessionMetadata session, CancellationToken cancellationToken = default) =>
        _db.StudioSessions.AddAsync(session, cancellationToken).AsTask();
}
