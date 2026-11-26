namespace GcsAutomation.AutomationWorker.PageObjects;

using GcsAutomation.Application.StudioSessions;
using GcsAutomation.AutomationWorker.Services;
using GcsAutomation.Domain.Common;
using Microsoft.Playwright;

/// <summary>
/// Page Object verifying authenticated Customer Studio landing state (both direct login and post-MFA resume).
/// </summary>
public sealed class StudioHomePage
{
    private readonly IPlaywrightBrowserSessionManager _sessionManager;

    public StudioHomePage(IPlaywrightBrowserSessionManager sessionManager)
    {
        _sessionManager = sessionManager;
    }

    public async Task<StudioAutomationOutcome> VerifyAuthenticatedAsync(
        Guid updateJobId,
        IPage page,
        StudioLoginSelectorProfile selectors,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(selectors.AuthenticatedHomeSelector))
        {
            var shot = await _sessionManager.CaptureMaskedDiagnosticScreenshotAsync(updateJobId, "missing_home_selector", cancellationToken);
            return new StudioAutomationOutcome(
                StudioSessionState.Failed,
                false,
                "Authenticated Studio home selector is not configured.",
                shot);
        }

        var homeMarker = page.Locator(selectors.AuthenticatedHomeSelector).First;
        if (!await homeMarker.IsVisibleAsync())
        {
            var shot = await _sessionManager.CaptureMaskedDiagnosticScreenshotAsync(updateJobId, "unverified_studio_home", cancellationToken);
            return new StudioAutomationOutcome(
                StudioSessionState.Failed,
                false,
                "Studio authenticated home page could not be verified.",
                shot);
        }

        return new StudioAutomationOutcome(
            StudioSessionState.Authenticated,
            false,
            "Customer Studio authenticated access confirmed.",
            null);
    }
}
