namespace GcsAutomation.Application.PreChecks;

using GcsAutomation.Application.Common.Models;
using GcsAutomation.Domain.PreChecks;
using GcsAutomation.Domain.Regions;

public interface IPreCheckRepository
{
    Task ReplacePreCheckDataAsync(
        Guid updateJobId,
        StudioVersionCheck versionCheck,
        ChemAdvisorCheck chemAdvisorCheck,
        IEnumerable<RegionDiscovery> regions,
        IEnumerable<PreCheckResult> results,
        CancellationToken cancellationToken = default);

    Task<StudioVersionCheck?> GetLatestVersionCheckAsync(Guid updateJobId, CancellationToken cancellationToken = default);
    Task<ChemAdvisorCheck?> GetLatestChemAdvisorCheckAsync(Guid updateJobId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RegionDiscovery>> GetRegionDiscoveriesAsync(Guid updateJobId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PreCheckResult>> GetPreCheckResultsAsync(Guid updateJobId, CancellationToken cancellationToken = default);
}

public interface IPreCheckService
{
    Task<Result<PreCheckSummaryDto>> RecordAndEvaluateAsync(
        Guid updateJobId,
        StudioPreCheckObservation observation,
        CancellationToken cancellationToken = default);

    Task<Result<PreCheckSummaryDto>> GetSummaryAsync(
        Guid updateJobId,
        CancellationToken cancellationToken = default);

    Task<Result<PreCheckSummaryDto>> ConfirmRegionsAsync(
        Guid updateJobId,
        ConfirmRegionsRequest request,
        CancellationToken cancellationToken = default);

    Task<Result<PreCheckSummaryDto>> DecidePreCheckApprovalAsync(
        Guid updateJobId,
        PreCheckApprovalRequest request,
        CancellationToken cancellationToken = default);
}
