namespace GcsAutomation.AutomationWorker.Orchestration;

using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.StudioSessions;
using GcsAutomation.AutomationWorker.PageObjects;
using GcsAutomation.AutomationWorker.Services;
using GcsAutomation.Domain.Common;

/// <summary>
/// Coordinates isolated Studio login, volatile credential zeroing, manual MFA pause/resume, and lock safety.
/// </summary>
public sealed class StudioConnectionExecutor
{
    private readonly IPlaywrightBrowserSessionManager _sessionManager;
    private readonly IVolatileCredentialStore _credentialStore;
    private readonly IStudioUrlValidator _urlValidator;
    private readonly EnvironmentLockCoordinator _lockCoordinator;

    public StudioConnectionExecutor(
        IPlaywrightBrowserSessionManager sessionManager,
        IVolatileCredentialStore credentialStore,
        IStudioUrlValidator urlValidator,
        EnvironmentLockCoordinator lockCoordinator)
    {
        _sessionManager = sessionManager;
        _credentialStore = credentialStore;
        _urlValidator = urlValidator;
        _lockCoordinator = lockCoordinator;
    }

    public async Task<StudioAutomationOutcome> ExecuteLoginAsync(
        Guid updateJobId,
        Guid customerEnvironmentId,
        bool allowConcurrent,
        string targetStudioUrl,
        StudioLoginSelectorProfile selectors,
        bool headless = true,
        CancellationToken cancellationToken = default)
    {
        if (!_lockCoordinator.TryAcquire(customerEnvironmentId, updateJobId, allowConcurrent))
        {
            return new StudioAutomationOutcome(
                StudioSessionState.Failed,
                false,
                "Another active update job already holds the lock for this Studio environment.",
                null);
        }

        var urlCheck = await _urlValidator.ValidateAsync(updateJobId, targetStudioUrl, cancellationToken);
        if (!urlCheck.IsAllowed)
        {
            _lockCoordinator.Release(customerEnvironmentId, updateJobId);
            return new StudioAutomationOutcome(
                StudioSessionState.Failed,
                false,
                urlCheck.RejectionReason ?? "Target URL failed allowlist validation.",
                null);
        }

        var creds = _credentialStore.Retrieve(updateJobId);
        if (creds is null)
        {
            _lockCoordinator.Release(customerEnvironmentId, updateJobId);
            return new StudioAutomationOutcome(
                StudioSessionState.Failed,
                false,
                "Studio credentials are missing or expired in volatile memory.",
                null);
        }

        var targetHost = new Uri(urlCheck.NormalizedUrl!).Host;

        try
        {
            var page = await _sessionManager.OpenIsolatedSessionAsync(updateJobId, headless, cancellationToken);
            var loginPage = new LoginPage(_sessionManager);
            var outcome = await loginPage.SignInAsync(
                updateJobId,
                page,
                urlCheck.NormalizedUrl!,
                creds.Username,
                creds.Password,
                selectors,
                redirectedHost => redirectedHost.Equals(targetHost, StringComparison.OrdinalIgnoreCase),
                cancellationToken);

            // Immediately clear credentials once submitted; if MFA is required, keep the isolated browser tab open.
            _credentialStore.Clear(updateJobId);

            if (outcome.ResultingState == StudioSessionState.Failed)
            {
                await _sessionManager.CloseSessionAsync(updateJobId);
                _lockCoordinator.Release(customerEnvironmentId, updateJobId);
            }

            return outcome;
        }
        catch (Exception ex)
        {
            _credentialStore.Clear(updateJobId);
            await _sessionManager.CloseSessionAsync(updateJobId);
            _lockCoordinator.Release(customerEnvironmentId, updateJobId);
            return new StudioAutomationOutcome(
                StudioSessionState.Failed,
                false,
                $"Browser connection failed: {ex.Message}",
                null);
        }
    }

    public async Task<StudioAutomationOutcome> ResumeAfterManualMfaAsync(
        Guid updateJobId,
        Guid customerEnvironmentId,
        StudioLoginSelectorProfile selectors,
        CancellationToken cancellationToken = default)
    {
        var page = _sessionManager.GetActivePage(updateJobId);
        if (page is null)
        {
            _lockCoordinator.Release(customerEnvironmentId, updateJobId);
            return new StudioAutomationOutcome(
                StudioSessionState.Disconnected,
                false,
                "No open Studio browser session found to resume after MFA.",
                null);
        }

        var homePage = new StudioHomePage(_sessionManager);
        return await homePage.VerifyAuthenticatedAsync(updateJobId, page, selectors, cancellationToken);
    }

    public async Task CloseAndReleaseAsync(Guid updateJobId, Guid customerEnvironmentId)
    {
        _credentialStore.Clear(updateJobId);
        await _sessionManager.CloseSessionAsync(updateJobId);
        _lockCoordinator.Release(customerEnvironmentId, updateJobId);
    }
}
