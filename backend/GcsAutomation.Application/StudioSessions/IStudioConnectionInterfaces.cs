namespace GcsAutomation.Application.StudioSessions;

using GcsAutomation.Application.Common.Models;
using GcsAutomation.Domain.StudioSessions;

public interface IStudioUrlValidator
{
    Task<StudioUrlValidationResult> ValidateAsync(
        Guid updateJobId,
        string studioUrl,
        CancellationToken cancellationToken = default);
}

public interface IStudioSessionRepository
{
    Task<StudioSessionMetadata?> GetLatestForJobAsync(Guid updateJobId, CancellationToken cancellationToken = default);
    Task AddAsync(StudioSessionMetadata session, CancellationToken cancellationToken = default);
}

public interface IStudioConnectionService
{
    Task<Result<StudioUrlValidationResult>> ValidateUrlAsync(
        Guid updateJobId,
        string studioUrl,
        CancellationToken cancellationToken = default);

    Task<Result<StudioSessionStatusDto>> GetLatestSessionAsync(
        Guid updateJobId,
        CancellationToken cancellationToken = default);

    Task<Result<StudioSessionStatusDto>> InitiateConnectionAsync(
        Guid updateJobId,
        ConnectStudioRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<StudioSessionStatusDto>> MarkMfaRequiredAsync(
        Guid updateJobId,
        string? reason = null,
        CancellationToken cancellationToken = default);

    Task<Result<StudioSessionStatusDto>> ConfirmMfaCompletedAsync(
        Guid updateJobId,
        string? remarks = null,
        CancellationToken cancellationToken = default);

    Task<Result<StudioSessionStatusDto>> DisconnectAsync(
        Guid updateJobId,
        string? reason = null,
        CancellationToken cancellationToken = default);
}
