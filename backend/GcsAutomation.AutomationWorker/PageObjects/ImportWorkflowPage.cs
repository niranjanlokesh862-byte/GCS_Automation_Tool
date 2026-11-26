namespace GcsAutomation.AutomationWorker.PageObjects;

using GcsAutomation.Application.SubformatResync;
using GcsAutomation.AutomationWorker.Services;
using Microsoft.Playwright;

public sealed record ImportExecutionResult(
    bool Succeeded,
    string ImportStatus,
    string FinalAction,
    bool WasDisconnected,
    string? ErrorDetails,
    string? ScreenshotPath);

/// <summary>
/// Shared Page Object for the verified Studio Import Workflow across Subformat and Rule Group resync.
/// Never reports success based solely on clicks; reads and verifies both ImportStatus='Complete' and FinalAction='No Change'.
/// </summary>
public sealed class ImportWorkflowPage
{
    private readonly IPlaywrightBrowserSessionManager _sessionManager;

    public ImportWorkflowPage(IPlaywrightBrowserSessionManager sessionManager)
    {
        _sessionManager = sessionManager;
    }

    public async Task<ImportExecutionResult> ExecuteVerifiedImportAsync(
        Guid updateJobId,
        IPage page,
        string regionOrCategory,
        string itemDescription,
        ImportWorkflowSelectorProfile selectors,
        Func<Task<string?>> readBackFinalAction,
        CancellationToken cancellationToken = default)
    {
        if (!selectors.HasImportSequenceSelectors)
        {
            var diag = await _sessionManager.CaptureMaskedDiagnosticScreenshotAsync(updateJobId, "import_unconfigured", cancellationToken);
            return new ImportExecutionResult(false, "NOT_VERIFIED", "Unknown", false, "Import workflow selectors are not configured.", diag);
        }

        // Auto-accept native browser confirm() dialogs during Check All Rebuild.
        void OnDialog(object? sender, IDialog dialog) => _ = dialog.AcceptAsync();
        page.Dialog += OnDialog;

        try
        {
            await page.Locator(selectors.CheckAllRebuildButtonSelector!).First.ClickAsync();

            if (!string.IsNullOrWhiteSpace(selectors.ConfirmRebuildModalOkSelector))
            {
                var okModalBtn = page.Locator(selectors.ConfirmRebuildModalOkSelector).First;
                if (await okModalBtn.IsVisibleAsync())
                {
                    await okModalBtn.ClickAsync();
                }
            }

            await page.Locator(selectors.CheckAllUseExistingButtonSelector!).First.ClickAsync();
            await page.Locator(selectors.CompleteButtonSelector!).First.ClickAsync();

            var statusLocator = page.Locator(selectors.ImportStatusTextSelector!).First;
            await statusLocator.WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Visible, Timeout = 30_000 });

            var observedStatus = (await statusLocator.InnerTextAsync())?.Trim() ?? string.Empty;
            if (!observedStatus.Equals("Complete", StringComparison.OrdinalIgnoreCase))
            {
                var failShot = await _sessionManager.CaptureMaskedDiagnosticScreenshotAsync(
                    updateJobId, $"import_incomplete_{regionOrCategory}_{itemDescription}", cancellationToken);
                return new ImportExecutionResult(false, observedStatus, "Unverified", false, $"Expected status 'Complete' but read '{observedStatus}'.", failShot);
            }

            await page.Locator(selectors.NextButtonSelector!).First.ClickAsync();
            await page.Locator(selectors.BackToImportContentButtonSelector!).First.ClickAsync();

            var finalAction = (await readBackFinalAction())?.Trim() ?? string.Empty;
            var shot = await _sessionManager.CaptureMaskedDiagnosticScreenshotAsync(
                updateJobId, $"import_verified_{regionOrCategory}_{itemDescription}", cancellationToken);

            var actionOk = finalAction.Equals("No Change", StringComparison.OrdinalIgnoreCase);
            return new ImportExecutionResult(
                actionOk,
                observedStatus,
                finalAction,
                false,
                actionOk ? null : $"Expected final Action 'No Change' but observed '{finalAction}'.",
                shot);
        }
        catch (PlaywrightException ex)
        {
            return new ImportExecutionResult(
                false,
                "Disconnected",
                "Unknown",
                true,
                $"Browser disconnected or interrupted during import: {ex.Message}",
                null);
        }
        finally
        {
            page.Dialog -= OnDialog;
        }
    }
}
