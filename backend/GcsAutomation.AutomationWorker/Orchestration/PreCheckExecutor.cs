namespace GcsAutomation.AutomationWorker.Orchestration;

using GcsAutomation.Application.PreChecks;
using GcsAutomation.AutomationWorker.PageObjects;
using GcsAutomation.AutomationWorker.Services;

/// <summary>
/// Runs read-only Studio Pre-Check inspections on the active authenticated Playwright session.
/// </summary>
public sealed class PreCheckExecutor
{
    private readonly IPlaywrightBrowserSessionManager _sessionManager;

    public PreCheckExecutor(IPlaywrightBrowserSessionManager sessionManager)
    {
        _sessionManager = sessionManager;
    }

    public async Task<StudioPreCheckObservation> InspectStudioAsync(
        Guid updateJobId,
        PreCheckSelectorProfile selectors,
        CancellationToken cancellationToken = default)
    {
        var page = _sessionManager.GetActivePage(updateJobId);
        if (page is null)
        {
            return new StudioPreCheckObservation(
                null, null, false,
                null, false,
                [], false,
                [], false,
                "No active authenticated Studio browser session was found.");
        }

        var (versionOk, version, patch) = await new AboutVersionPage().ReadVersionAsync(page, selectors);
        var (chemOk, quarter) = await new RegLoaderPage().ReadChemAdvisorQuarterAsync(page, selectors);
        var (subOk, subEntries) = await new SubformatFromGcsPage().DiscoverRegionsAsync(page, selectors);
        var (rgOk, rgEntries) = await new RuleGroupFromGcsPage().DiscoverEntriesAsync(page, selectors);

        return new StudioPreCheckObservation(
            version,
            patch,
            versionOk,
            quarter,
            chemOk,
            subEntries,
            subOk,
            rgEntries,
            rgOk,
            null);
    }
}
