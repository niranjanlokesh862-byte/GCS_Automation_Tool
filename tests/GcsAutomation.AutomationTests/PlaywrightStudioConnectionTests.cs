namespace GcsAutomation.AutomationTests;

using System.Net;
using System.Net.Sockets;
using System.Text;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.StudioSessions;
using GcsAutomation.AutomationWorker.Orchestration;
using GcsAutomation.AutomationWorker.Services;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Customers;
using GcsAutomation.Domain.UpdateJobs;
using GcsAutomation.Infrastructure.Security;
using GcsAutomation.Infrastructure.StudioSessions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;

public sealed class PlaywrightStudioConnectionTests
{
    [Fact]
    public async Task MockStudio_Login_Detects_Manual_Mfa_Pauses_And_Resumes_In_Same_Context()
    {
        var port = GetFreeTcpPort();
        var baseUrl = $"http://127.0.0.1:{port}/";
        var diagRoot = Path.Combine(Path.GetTempPath(), "gcs_pw_diag_" + Guid.NewGuid().ToString("N"));

        using var server = StartMockStudioServer(baseUrl);
        try
        {
            var jobId = Guid.NewGuid();
            var envId = Guid.NewGuid();
            var job = new UpdateJob
            {
                Id = jobId,
                EnvironmentType = EnvironmentType.NonProduction,
                CustomerEnvironmentId = envId,
                CustomerEnvironment = new CustomerEnvironment
                {
                    Id = envId,
                    EnvironmentName = "MockStudio",
                    EnvironmentType = EnvironmentType.NonProduction,
                    StudioBaseUrl = baseUrl,
                    IsAllowlisted = true
                }
            };

            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["StudioSecurity:AllowHttpForNonProd"] = "true",
                    ["StudioSecurity:RejectUnlistedDestinations"] = "true",
                    ["StudioSecurity:AllowedHostPatterns:0"] = "127.0.0.1",
                    ["Storage:EvidenceArtifactsRoot"] = diagRoot
                })
                .Build();

            var credStore = new InMemoryVolatileCredentialStore(DataProtectionProvider.Create("PlaywrightTests"));
            credStore.Store(jobId, "test.operator", "MockPass!42", TimeSpan.FromMinutes(5));

            var urlValidator = new StudioUrlValidator(new SingleJobRepo(job), new EmptyConfigRepo(), config);
            var lockCoordinator = new EnvironmentLockCoordinator();
            await using var sessionManager = new PlaywrightBrowserSessionManager(config);

            var executor = new StudioConnectionExecutor(sessionManager, credStore, urlValidator, lockCoordinator);

            // 1. Verify unconfigured selectors stop safely without guessing
            var unconfigured = await executor.ExecuteLoginAsync(
                jobId, envId, false, baseUrl + "login", new StudioLoginSelectorProfile(), headless: true);
            Assert.Equal(StudioSessionState.Failed, unconfigured.ResultingState);

            // 2. Re-store credentials and run with MockStudio test selectors -> expects MFA pause
            credStore.Store(jobId, "test.operator", "MockPass!42", TimeSpan.FromMinutes(5));
            var testSelectors = new StudioLoginSelectorProfile
            {
                UsernameSelector = "#username",
                PasswordSelector = "#password",
                SubmitSelector = "#btnLogin",
                MfaIndicatorSelector = "#mfa-challenge",
                AuthenticatedHomeSelector = "#studio-home",
                ExpectedPageTitleContains = "MockStudio"
            };

            var loginOutcome = await executor.ExecuteLoginAsync(
                jobId, envId, false, baseUrl + "login", testSelectors, headless: true);

            Assert.Equal(StudioSessionState.AwaitingMfa, loginOutcome.ResultingState);
            Assert.True(loginOutcome.MfaRequired);
            Assert.Null(credStore.Retrieve(jobId)); // Volatile credentials cleared once login submitted

            // 3. Simulate employee completing manual MFA in the SAME open isolated Playwright page
            var activePage = sessionManager.GetActivePage(jobId);
            Assert.NotNull(activePage);
            await activePage!.FillAsync("#otp", "123456");
            await activePage.ClickAsync("#btnVerifyMfa");
            await activePage.WaitForSelectorAsync("#studio-home");

            // 4. Resume workflow and verify StudioHomePage confirms authenticated access
            var resumeOutcome = await executor.ResumeAfterManualMfaAsync(jobId, envId, testSelectors);
            Assert.Equal(StudioSessionState.Authenticated, resumeOutcome.ResultingState);
            Assert.False(resumeOutcome.MfaRequired);

            // 5. Close session and verify isolated context is disposed
            await executor.CloseAndReleaseAsync(jobId, envId);
            Assert.Null(sessionManager.GetActivePage(jobId));
        }
        finally
        {
            if (Directory.Exists(diagRoot))
            {
                Directory.Delete(diagRoot, recursive: true);
            }
        }
    }

    [Fact]
    public async Task Unexpected_Page_Stops_And_Captures_Diagnostic_Screenshot()
    {
        var port = GetFreeTcpPort();
        var baseUrl = $"http://127.0.0.1:{port}/";
        var diagRoot = Path.Combine(Path.GetTempPath(), "gcs_pw_unexpected_" + Guid.NewGuid().ToString("N"));

        using var server = StartMockStudioServer(baseUrl);
        try
        {
            var jobId = Guid.NewGuid();
            var envId = Guid.NewGuid();
            var job = new UpdateJob
            {
                Id = jobId,
                EnvironmentType = EnvironmentType.NonProduction,
                CustomerEnvironmentId = envId
            };

            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["StudioSecurity:AllowHttpForNonProd"] = "true",
                    ["StudioSecurity:RejectUnlistedDestinations"] = "true",
                    ["StudioSecurity:AllowedHostPatterns:0"] = "127.0.0.1",
                    ["Storage:EvidenceArtifactsRoot"] = diagRoot
                })
                .Build();

            var credStore = new InMemoryVolatileCredentialStore(DataProtectionProvider.Create("PlaywrightTests"));
            credStore.Store(jobId, "test.operator", "MockPass!42", TimeSpan.FromMinutes(5));

            var urlValidator = new StudioUrlValidator(new SingleJobRepo(job), new EmptyConfigRepo(), config);
            await using var sessionManager = new PlaywrightBrowserSessionManager(config);
            var executor = new StudioConnectionExecutor(sessionManager, credStore, urlValidator, new EnvironmentLockCoordinator());

            var selectors = new StudioLoginSelectorProfile
            {
                UsernameSelector = "#username",
                PasswordSelector = "#password",
                SubmitSelector = "#btnLogin",
                ExpectedPageTitleContains = "MockStudio Login"
            };

            var outcome = await executor.ExecuteLoginAsync(
                jobId, envId, false, baseUrl + "unexpected", selectors, headless: true);

            Assert.Equal(StudioSessionState.Failed, outcome.ResultingState);
            Assert.NotNull(outcome.DiagnosticScreenshotPath);
            Assert.True(File.Exists(outcome.DiagnosticScreenshotPath));
        }
        finally
        {
            if (Directory.Exists(diagRoot))
            {
                Directory.Delete(diagRoot, recursive: true);
            }
        }
    }

    private static IDisposable StartMockStudioServer(string prefix)
    {
        var listener = new HttpListener();
        listener.Prefixes.Add(prefix);
        listener.Start();

        var cts = new CancellationTokenSource();
        _ = Task.Run(async () =>
        {
            while (!cts.IsCancellationRequested)
            {
                HttpListenerContext ctx;
                try
                {
                    ctx = await listener.GetContextAsync();
                }
                catch
                {
                    break;
                }

                var path = ctx.Request.Url?.AbsolutePath ?? "/";
                var html = path switch
                {
                    "/login" => """
                        <!doctype html><html><head><title>MockStudio Login</title></head><body>
                        <form action="/mfa" method="get">
                          <input id="username" name="username" />
                          <input id="password" type="password" name="password" />
                          <button id="btnLogin" type="submit">Sign In</button>
                        </form></body></html>
                        """,
                    "/mfa" => """
                        <!doctype html><html><head><title>MockStudio MFA</title></head><body>
                        <div id="mfa-challenge">Enter OTP</div>
                        <form action="/home" method="get">
                          <input id="otp" autocomplete="one-time-code" />
                          <button id="btnVerifyMfa" type="submit">Verify MFA</button>
                        </form></body></html>
                        """,
                    "/home" => """
                        <!doctype html><html><head><title>MockStudio Home</title></head><body>
                        <div id="studio-home">WERCS GCS Studio Ready</div></body></html>
                        """,
                    _ => """
                        <!doctype html><html><head><title>Maintenance Notice</title></head><body>
                        <h1>Unexpected Page</h1></body></html>
                        """
                };

                var bytes = Encoding.UTF8.GetBytes(html);
                ctx.Response.ContentType = "text/html; charset=utf-8";
                ctx.Response.ContentLength64 = bytes.Length;
                await ctx.Response.OutputStream.WriteAsync(bytes);
                ctx.Response.Close();
            }
        }, cts.Token);

        return new ListenerHandle(listener, cts);
    }

    private static int GetFreeTcpPort()
    {
        using var tcp = new TcpListener(IPAddress.Loopback, 0);
        tcp.Start();
        return ((IPEndPoint)tcp.LocalEndpoint).Port;
    }

    private sealed class ListenerHandle(HttpListener listener, CancellationTokenSource cts) : IDisposable
    {
        public void Dispose()
        {
            cts.Cancel();
            listener.Close();
            cts.Dispose();
        }
    }

    private sealed class SingleJobRepo(UpdateJob job) : IUpdateJobRepository
    {
        public Task<UpdateJob?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(id == job.Id ? job : null);
        public Task<IReadOnlyList<UpdateJob>> ListRecentAsync(int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<UpdateJob>>([job]);
        public Task<bool> HasActiveJobForEnvironmentAsync(Guid customerEnvironmentId, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);
        public Task AddAsync(UpdateJob j, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class EmptyConfigRepo : IWorkflowConfigurationRepository
    {
        public Task<IReadOnlyList<WorkflowConfiguration>> ListActiveAsync(string? category = null, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<WorkflowConfiguration>>([]);
        public Task<WorkflowConfiguration?> GetByKeyAsync(string category, string configKey, CancellationToken cancellationToken = default) =>
            Task.FromResult<WorkflowConfiguration?>(null);
        public Task UpsertAsync(WorkflowConfiguration configuration, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }
}
