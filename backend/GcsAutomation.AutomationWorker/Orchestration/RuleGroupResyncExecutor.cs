namespace GcsAutomation.AutomationWorker.Orchestration;

using GcsAutomation.Application.RuleGroupResync;
using GcsAutomation.Application.SubformatResync;
using GcsAutomation.AutomationWorker.PageObjects;
using GcsAutomation.AutomationWorker.Services;
using Microsoft.Playwright;

/// <summary>
/// Executes Playwright Rule Group from GCS operations, reusing ImportWorkflowPage and strictly enforcing
/// Japan exclusion and explicit Force Resync approval gates.
/// </summary>
public sealed class RuleGroupResyncExecutor
{
    private readonly IPlaywrightBrowserSessionManager _sessionManager;

    public RuleGroupResyncExecutor(IPlaywrightBrowserSessionManager sessionManager)
    {
        _sessionManager = sessionManager;
    }

    public async Task<string?> InspectRuleGroupActionAsync(
        Guid updateJobId,
        string regionOrCategoryName,
        string ruleGroupName,
        ImportWorkflowSelectorProfile selectors)
    {
        if (regionOrCategoryName.Contains("Japan", StringComparison.OrdinalIgnoreCase) ||
            ruleGroupName.Contains("Japan", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Japan is strictly excluded from standard Rule Group resync.");
        }

        var page = _sessionManager.GetActivePage(updateJobId)
            ?? throw new InvalidOperationException("No active Studio browser session found.");

        if (!string.IsNullOrWhiteSpace(selectors.NavigationSelector))
        {
            await page.Locator(selectors.NavigationSelector).First.ClickAsync();
        }

        if (!string.IsNullOrWhiteSpace(selectors.RegionSelectSelector))
        {
            await page.Locator(selectors.RegionSelectSelector).First.SelectOptionAsync(new SelectOptionValue { Label = regionOrCategoryName });
        }

        var row = page.Locator(selectors.RowItemSelector!).Filter(new LocatorFilterOptions { HasText = ruleGroupName }).First;
        if (await row.CountAsync() == 0 || !await row.IsVisibleAsync())
        {
            return null;
        }

        return (await row.Locator(selectors.RowActionCellSelector!).First.InnerTextAsync())?.Trim();
    }

    public async Task<RecordRuleGroupImportOutcomeRequest> PerformForceResyncAndImportAsync(
        Guid updateJobId,
        Guid ruleGroupRecordId,
        string regionOrCategoryName,
        string ruleGroupName,
        bool requiresForceResync,
        bool forceResyncExplicitlyApproved,
        ImportWorkflowSelectorProfile selectors,
        CancellationToken cancellationToken = default)
    {
        if (regionOrCategoryName.Contains("Japan", StringComparison.OrdinalIgnoreCase) ||
            ruleGroupName.Contains("Japan", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Japan cannot be processed in standard Rule Group resync.");
        }

        if (requiresForceResync && !forceResyncExplicitlyApproved)
        {
            throw new InvalidOperationException("Force Resync cannot execute without explicit employee approval.");
        }

        var page = _sessionManager.GetActivePage(updateJobId)
            ?? throw new InvalidOperationException("No active Studio browser session found.");

        var row = page.Locator(selectors.RowItemSelector!).Filter(new LocatorFilterOptions { HasText = ruleGroupName }).First;
        string? actionAfterForce = null;

        if (requiresForceResync)
        {
            await row.Locator(selectors.ForceResyncButtonSelector!).First.ClickAsync();
            actionAfterForce = (await row.Locator(selectors.RowActionCellSelector!).First.InnerTextAsync())?.Trim();
            if (!string.Equals(actionAfterForce, "Import", StringComparison.OrdinalIgnoreCase))
            {
                return new RecordRuleGroupImportOutcomeRequest(
                    ruleGroupRecordId, actionAfterForce, "Blocked", actionAfterForce ?? "Unknown", false,
                    $"Expected Action 'Import' after Force Resync, observed '{actionAfterForce}'.");
            }
        }

        if (!string.IsNullOrWhiteSpace(selectors.SelectRecordCheckboxOrLinkSelector))
        {
            await row.Locator(selectors.SelectRecordCheckboxOrLinkSelector).First.ClickAsync();
        }

        var importRes = await new ImportWorkflowPage(_sessionManager).ExecuteVerifiedImportAsync(
            updateJobId,
            page,
            regionOrCategoryName,
            ruleGroupName,
            selectors,
            async () =>
            {
                var updatedRow = page.Locator(selectors.RowItemSelector!).Filter(new LocatorFilterOptions { HasText = ruleGroupName }).First;
                return (await updatedRow.Locator(selectors.RowActionCellSelector!).First.InnerTextAsync())?.Trim();
            },
            cancellationToken);

        return new RecordRuleGroupImportOutcomeRequest(
            ruleGroupRecordId,
            actionAfterForce,
            importRes.ImportStatus,
            importRes.FinalAction,
            importRes.WasDisconnected,
            importRes.ErrorDetails,
            importRes.ScreenshotPath);
    }
}
