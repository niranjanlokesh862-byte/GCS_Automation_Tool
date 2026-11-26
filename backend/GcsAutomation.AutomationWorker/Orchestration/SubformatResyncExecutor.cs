namespace GcsAutomation.AutomationWorker.Orchestration;

using GcsAutomation.Application.SubformatResync;
using GcsAutomation.AutomationWorker.PageObjects;
using GcsAutomation.AutomationWorker.Services;
using GcsAutomation.Domain.Common;
using Microsoft.Playwright;

/// <summary>
/// Executes Playwright actions for Subformat from GCS while strictly enforcing Japan exclusion,
/// Force Resync approval gates, and verified import checks.
/// </summary>
public sealed class SubformatResyncExecutor
{
    private readonly IPlaywrightBrowserSessionManager _sessionManager;

    public SubformatResyncExecutor(IPlaywrightBrowserSessionManager sessionManager)
    {
        _sessionManager = sessionManager;
    }

    public async Task<InspectSubformatItemRequest> InspectRegionItemAsync(
        Guid updateJobId,
        string regionCode,
        SubformatItemType itemType,
        string filterDescription,
        ImportWorkflowSelectorProfile selectors,
        CancellationToken cancellationToken = default)
    {
        if (regionCode.Contains("Japan", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Japan must never be inspected or processed inside the standard Subformat loop.");
        }

        var page = _sessionManager.GetActivePage(updateJobId)
            ?? throw new InvalidOperationException("No active Studio browser session found.");

        if (!string.IsNullOrWhiteSpace(selectors.NavigationSelector))
        {
            await page.Locator(selectors.NavigationSelector).First.ClickAsync();
        }

        if (!string.IsNullOrWhiteSpace(selectors.RegionSelectSelector))
        {
            await page.Locator(selectors.RegionSelectSelector).First.SelectOptionAsync(new SelectOptionValue { Label = regionCode });
        }

        if (!string.IsNullOrWhiteSpace(selectors.DescriptionFilterInputSelector))
        {
            await page.Locator(selectors.DescriptionFilterInputSelector).First.FillAsync(filterDescription);
            if (!string.IsNullOrWhiteSpace(selectors.FilterApplyButtonSelector))
            {
                await page.Locator(selectors.FilterApplyButtonSelector).First.ClickAsync();
            }
        }

        if (string.IsNullOrWhiteSpace(selectors.RowItemSelector) || string.IsNullOrWhiteSpace(selectors.RowActionCellSelector))
        {
            return new InspectSubformatItemRequest(regionCode, itemType, filterDescription, false, null);
        }

        var row = page.Locator(selectors.RowItemSelector).Filter(new LocatorFilterOptions { HasText = filterDescription }).First;
        if (await row.CountAsync() == 0 || !await row.IsVisibleAsync())
        {
            return new InspectSubformatItemRequest(regionCode, itemType, filterDescription, false, null);
        }

        var actionText = (await row.Locator(selectors.RowActionCellSelector).First.InnerTextAsync())?.Trim();
        return new InspectSubformatItemRequest(regionCode, itemType, filterDescription, true, actionText);
    }

    public async Task<RecordSubformatImportOutcomeRequest> PerformForceResyncAndImportAsync(
        Guid updateJobId,
        Guid subformatRecordId,
        string regionCode,
        string filterDescription,
        bool requiresForceResync,
        bool forceResyncExplicitlyApproved,
        ImportWorkflowSelectorProfile selectors,
        CancellationToken cancellationToken = default)
    {
        if (regionCode.Contains("Japan", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Japan cannot be processed in standard Subformat resync.");
        }

        if (requiresForceResync && !forceResyncExplicitlyApproved)
        {
            throw new InvalidOperationException("Force Resync cannot execute without explicit employee approval.");
        }

        var page = _sessionManager.GetActivePage(updateJobId)
            ?? throw new InvalidOperationException("No active Studio browser session found.");

        var row = page.Locator(selectors.RowItemSelector!).Filter(new LocatorFilterOptions { HasText = filterDescription }).First;
        string? actionAfterForce = null;

        if (requiresForceResync)
        {
            if (string.IsNullOrWhiteSpace(selectors.ForceResyncButtonSelector))
            {
                return new RecordSubformatImportOutcomeRequest(
                    subformatRecordId, null, "Blocked", "No Change", false, "Force Resync selector not configured.");
            }

            await row.Locator(selectors.ForceResyncButtonSelector).First.ClickAsync();
            actionAfterForce = (await row.Locator(selectors.RowActionCellSelector!).First.InnerTextAsync())?.Trim();

            if (!string.Equals(actionAfterForce, "Import", StringComparison.OrdinalIgnoreCase))
            {
                return new RecordSubformatImportOutcomeRequest(
                    subformatRecordId, actionAfterForce, "Blocked", actionAfterForce ?? "Unknown", false,
                    $"Expected Action to transition to 'Import' after Force Resync, but observed '{actionAfterForce}'.");
            }
        }

        if (!string.IsNullOrWhiteSpace(selectors.SelectRecordCheckboxOrLinkSelector))
        {
            await row.Locator(selectors.SelectRecordCheckboxOrLinkSelector).First.ClickAsync();
        }

        var importPage = new ImportWorkflowPage(_sessionManager);
        var importRes = await importPage.ExecuteVerifiedImportAsync(
            updateJobId,
            page,
            regionCode,
            filterDescription,
            selectors,
            async () =>
            {
                var updatedRow = page.Locator(selectors.RowItemSelector!).Filter(new LocatorFilterOptions { HasText = filterDescription }).First;
                return (await updatedRow.Locator(selectors.RowActionCellSelector!).First.InnerTextAsync())?.Trim();
            },
            cancellationToken);

        return new RecordSubformatImportOutcomeRequest(
            subformatRecordId,
            actionAfterForce,
            importRes.ImportStatus,
            importRes.FinalAction,
            importRes.WasDisconnected,
            importRes.ErrorDetails,
            importRes.ScreenshotPath);
    }
}
