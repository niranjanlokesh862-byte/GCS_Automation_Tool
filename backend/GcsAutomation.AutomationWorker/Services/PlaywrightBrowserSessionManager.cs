namespace GcsAutomation.AutomationWorker.Services;

using System.Collections.Concurrent;
using Microsoft.Extensions.Configuration;
using Microsoft.Playwright;

public interface IPlaywrightBrowserSessionManager : IAsyncDisposable
{
    Task<IPage> OpenIsolatedSessionAsync(
        Guid updateJobId,
        bool headless = true,
        CancellationToken cancellationToken = default);

    IPage? GetActivePage(Guid updateJobId);

    Task<string?> CaptureMaskedDiagnosticScreenshotAsync(
        Guid updateJobId,
        string diagnosticName,
        CancellationToken cancellationToken = default);

    Task CloseSessionAsync(Guid updateJobId);
}

/// <summary>
/// Manages isolated per-job Playwright browser contexts with zero persisted cookies or storage state.
/// </summary>
public sealed class PlaywrightBrowserSessionManager : IPlaywrightBrowserSessionManager
{
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private readonly ConcurrentDictionary<Guid, (IBrowserContext Context, IPage Page)> _sessions = new();
    private readonly string _diagnosticsRoot;

    private IPlaywright? _playwright;
    private IBrowser? _browser;

    public PlaywrightBrowserSessionManager(IConfiguration configuration)
    {
        var configuredRoot = configuration["Storage:EvidenceArtifactsRoot"];
        _diagnosticsRoot = string.IsNullOrWhiteSpace(configuredRoot) || configuredRoot.StartsWith('<')
            ? Path.Combine(AppContext.BaseDirectory, "App_Data", "Diagnostics")
            : Path.Combine(configuredRoot, "Diagnostics");
    }

    public async Task<IPage> OpenIsolatedSessionAsync(
        Guid updateJobId,
        bool headless = true,
        CancellationToken cancellationToken = default)
    {
        await CloseSessionAsync(updateJobId);
        var browser = await EnsureBrowserAsync(headless);

        // Fresh incognito-like BrowserContext: no persisted cookies, no storage state.
        var context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            AcceptDownloads = false,
            IgnoreHTTPSErrors = false
        });

        var page = await context.NewPageAsync();
        _sessions[updateJobId] = (context, page);
        return page;
    }

    public IPage? GetActivePage(Guid updateJobId) =>
        _sessions.TryGetValue(updateJobId, out var session) ? session.Page : null;

    public async Task<string?> CaptureMaskedDiagnosticScreenshotAsync(
        Guid updateJobId,
        string diagnosticName,
        CancellationToken cancellationToken = default)
    {
        if (!_sessions.TryGetValue(updateJobId, out var session))
        {
            return null;
        }

        // Mask sensitive inputs (password / OTP / token fields) before taking screenshot.
        await session.Page.EvaluateAsync(@"() => {
            document.querySelectorAll('input[type=""password""], input[autocomplete=""one-time-code""]').forEach(el => {
                el.value = '********';
            });
        }");

        var jobDir = Path.Combine(_diagnosticsRoot, updateJobId.ToString("N"));
        Directory.CreateDirectory(jobDir);
        var safeName = string.Concat(diagnosticName.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        var filePath = Path.Combine(jobDir, $"{DateTimeOffset.UtcNow:yyyyMMddHHmmss}_{safeName}.png");

        await session.Page.ScreenshotAsync(new PageScreenshotOptions
        {
            Path = filePath,
            FullPage = true
        });

        return filePath;
    }

    public async Task CloseSessionAsync(Guid updateJobId)
    {
        if (_sessions.TryRemove(updateJobId, out var session))
        {
            try
            {
                await session.Context.ClearCookiesAsync();
                await session.Context.CloseAsync();
            }
            catch
            {
                // Best-effort cleanup on disconnected context.
            }
        }
    }

    private async Task<IBrowser> EnsureBrowserAsync(bool headless)
    {
        if (_browser is { IsConnected: true })
        {
            return _browser;
        }

        await _initLock.WaitAsync();
        try
        {
            if (_browser is { IsConnected: true })
            {
                return _browser;
            }

            _playwright ??= await Playwright.CreateAsync();
            _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
            {
                Headless = headless
            });
            return _browser;
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var key in _sessions.Keys.ToArray())
        {
            await CloseSessionAsync(key);
        }

        if (_browser is not null)
        {
            await _browser.CloseAsync();
        }
        _playwright?.Dispose();
        _initLock.Dispose();
    }
}
