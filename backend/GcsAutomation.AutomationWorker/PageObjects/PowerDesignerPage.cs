namespace GcsAutomation.AutomationWorker.PageObjects;

using GcsAutomation.Application.Backups;
using GcsAutomation.AutomationWorker.Services;
using Microsoft.Playwright;

/// <summary>
/// Page Object for 'Authoring -> Power Designer' Old Authoring Template Backup.
/// Uses centrally configured selectors and SOP naming policy only.
/// </summary>
public sealed class PowerDesignerPage
{
    private readonly IPlaywrightBrowserSessionManager _sessionManager;

    public PowerDesignerPage(IPlaywrightBrowserSessionManager sessionManager)
    {
        _sessionManager = sessionManager;
    }

    public async Task<RecordRegionBackupInput> CreateAndVerifyBackupAsync(
        Guid updateJobId,
        IPage page,
        string regionCode,
        BackupSopPolicy policy,
        string formattedDescription,
        PowerDesignerSelectorProfile selectors,
        CancellationToken cancellationToken = default)
    {
        if (!selectors.HasRequiredSelectors)
        {
            var diag = await _sessionManager.CaptureMaskedDiagnosticScreenshotAsync(updateJobId, $"backup_unconfigured_{regionCode}", cancellationToken);
            return new RecordRegionBackupInput(
                regionCode, policy.BackupCode, formattedDescription, policy.SourceTemplateName,
                false, "Power Designer selectors are not configured.", diag);
        }

        if (!string.IsNullOrWhiteSpace(selectors.PowerDesignerNavSelector))
        {
            await page.Locator(selectors.PowerDesignerNavSelector).First.ClickAsync();
        }

        var regionSelect = page.Locator(selectors.RegionSelectSelector!).First;
        if (!await regionSelect.IsVisibleAsync())
        {
            var diag = await _sessionManager.CaptureMaskedDiagnosticScreenshotAsync(updateJobId, $"backup_missing_region_{regionCode}", cancellationToken);
            return new RecordRegionBackupInput(
                regionCode, policy.BackupCode, formattedDescription, policy.SourceTemplateName,
                false, "Region selector not visible in Power Designer.", diag);
        }

        await regionSelect.SelectOptionAsync(new SelectOptionValue { Label = regionCode });

        if (!string.IsNullOrWhiteSpace(selectors.ContinueButtonSelector))
        {
            await page.Locator(selectors.ContinueButtonSelector).First.ClickAsync();
        }

        if (!string.IsNullOrWhiteSpace(selectors.FormatSubformatNavSelector))
        {
            await page.Locator(selectors.FormatSubformatNavSelector).First.ClickAsync();
        }

        await page.Locator(selectors.NewSubformatButtonSelector!).First.ClickAsync();
        await page.Locator(selectors.BackupCodeInputSelector!).First.FillAsync(policy.BackupCode);
        await page.Locator(selectors.DescriptionInputSelector!).First.FillAsync(formattedDescription);

        if (!string.IsNullOrWhiteSpace(selectors.CopyFromTemplateSelector))
        {
            await page.Locator(selectors.CopyFromTemplateSelector).First.SelectOptionAsync(
                new SelectOptionValue { Label = policy.SourceTemplateName });
        }

        if (!string.IsNullOrWhiteSpace(selectors.CreateAllSectionsButtonSelector))
        {
            await page.Locator(selectors.CreateAllSectionsButtonSelector).First.ClickAsync();
        }

        await page.Locator(selectors.SaveButtonSelector!).First.ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

        // Verify created backup actually appears in Studio list before marking complete.
        var verificationText = await page.Locator(selectors.BackupVerificationListSelector!).First.InnerTextAsync();
        var verified = verificationText.Contains(formattedDescription, StringComparison.OrdinalIgnoreCase)
                    || verificationText.Contains(policy.BackupCode, StringComparison.OrdinalIgnoreCase);

        var shot = await _sessionManager.CaptureMaskedDiagnosticScreenshotAsync(updateJobId, $"backup_result_{regionCode}", cancellationToken);

        return new RecordRegionBackupInput(
            regionCode,
            policy.BackupCode,
            formattedDescription,
            policy.SourceTemplateName,
            verified,
            verified ? "Verified in Studio" : "Backup not detected in Studio verification list",
            shot);
    }
}
