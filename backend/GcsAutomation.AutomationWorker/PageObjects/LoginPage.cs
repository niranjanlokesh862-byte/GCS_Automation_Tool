namespace GcsAutomation.AutomationWorker.PageObjects;

using GcsAutomation.Application.StudioSessions;
using GcsAutomation.AutomationWorker.Services;
using GcsAutomation.Domain.Common;
using Microsoft.Playwright;

/// <summary>
/// Page Object for Customer Studio login and MFA detection.
/// Uses centrally configured selectors only; never invents Studio selectors.
/// </summary>
public sealed class LoginPage
{
    private readonly IPlaywrightBrowserSessionManager _sessionManager;

    public LoginPage(IPlaywrightBrowserSessionManager sessionManager)
    {
        _sessionManager = sessionManager;
    }

    public async Task<StudioAutomationOutcome> SignInAsync(
        Guid updateJobId,
        IPage page,
        string targetStudioUrl,
        string username,
        string password,
        StudioLoginSelectorProfile selectors,
        Func<string, bool> isAllowedRedirectHost,
        CancellationToken cancellationToken = default)
    {
        if (!selectors.HasLoginSelectors)
        {
            return new StudioAutomationOutcome(
                StudioSessionState.Failed,
                false,
                "Studio login selectors are not configured. Inspect approved non-production Studio and configure StudioSelectors before automation.",
                null);
        }

        await page.GotoAsync(targetStudioUrl, new PageGotoOptions
        {
            WaitUntil = WaitUntilState.DOMContentLoaded,
            Timeout = 30_000
        });

        if (Uri.TryCreate(page.Url, UriKind.Absolute, out var landedUri) && !isAllowedRedirectHost(landedUri.Host))
        {
            var shot = await _sessionManager.CaptureMaskedDiagnosticScreenshotAsync(updateJobId, "blocked_redirect", cancellationToken);
            return new StudioAutomationOutcome(
                StudioSessionState.Failed,
                false,
                $"Navigation redirected to unlisted host '{landedUri.Host}'. Stopped for security review.",
                shot);
        }

        if (!string.IsNullOrWhiteSpace(selectors.ExpectedPageTitleContains))
        {
            var title = await page.TitleAsync();
            if (!title.Contains(selectors.ExpectedPageTitleContains, StringComparison.OrdinalIgnoreCase))
            {
                var shot = await _sessionManager.CaptureMaskedDiagnosticScreenshotAsync(updateJobId, "unexpected_login_page", cancellationToken);
                return new StudioAutomationOutcome(
                    StudioSessionState.Failed,
                    false,
                    $"Unexpected Studio page title '{title}'. Halted for employee review.",
                    shot);
            }
        }

        var userInput = page.Locator(selectors.UsernameSelector!).First;
        var passInput = page.Locator(selectors.PasswordSelector!).First;
        var submitBtn = page.Locator(selectors.SubmitSelector!).First;

        if (!await userInput.IsVisibleAsync() || !await passInput.IsVisibleAsync() || !await submitBtn.IsVisibleAsync())
        {
            var shot = await _sessionManager.CaptureMaskedDiagnosticScreenshotAsync(updateJobId, "missing_login_controls", cancellationToken);
            return new StudioAutomationOutcome(
                StudioSessionState.Failed,
                false,
                "Expected Studio login controls were not visible on the page. Halted for review.",
                shot);
        }

        await userInput.FillAsync(username);
        await passInput.FillAsync(password);
        await submitBtn.ClickAsync();

        var outcomeLocators = new[]
        {
            selectors.LoginErrorSelector,
            selectors.MfaIndicatorSelector,
            selectors.AuthenticatedHomeSelector
        }
        .Where(s => !string.IsNullOrWhiteSpace(s))
        .Select(s => page.Locator(s!))
        .ToList();

        if (outcomeLocators.Count > 0)
        {
            var combined = outcomeLocators[0];
            for (var i = 1; i < outcomeLocators.Count; i++)
            {
                combined = combined.Or(outcomeLocators[i]);
            }

            try
            {
                await combined.First.WaitForAsync(new LocatorWaitForOptions
                {
                    State = WaitForSelectorState.Visible,
                    Timeout = 10_000
                });
            }
            catch (TimeoutException)
            {
                // Handled below by checking each indicator and capturing diagnostic screenshot.
            }
            catch (PlaywrightException)
            {
                await page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
            }
        }
        else
        {
            await page.WaitForLoadStateAsync(LoadState.Load);
        }

        if (!string.IsNullOrWhiteSpace(selectors.LoginErrorSelector) &&
            await page.Locator(selectors.LoginErrorSelector).First.IsVisibleAsync())
        {
            var shot = await _sessionManager.CaptureMaskedDiagnosticScreenshotAsync(updateJobId, "login_rejected", cancellationToken);
            return new StudioAutomationOutcome(
                StudioSessionState.Failed,
                false,
                "Studio login error banner detected after credential submission.",
                shot);
        }

        if (!string.IsNullOrWhiteSpace(selectors.MfaIndicatorSelector) &&
            await page.Locator(selectors.MfaIndicatorSelector).First.IsVisibleAsync())
        {
            return new StudioAutomationOutcome(
                StudioSessionState.AwaitingMfa,
                true,
                "MFA challenge detected. Paused for manual employee MFA completion.",
                null);
        }

        var homePage = new StudioHomePage(_sessionManager);
        return await homePage.VerifyAuthenticatedAsync(updateJobId, page, selectors, cancellationToken);
    }
}
