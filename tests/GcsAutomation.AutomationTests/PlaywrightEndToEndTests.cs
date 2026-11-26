namespace GcsAutomation.AutomationTests;

using System.Net;
using System.Net.Sockets;
using System.Text;
using GcsAutomation.Application.Backups;
using GcsAutomation.Application.Common.Interfaces;
using GcsAutomation.Application.PreChecks;
using GcsAutomation.Application.StudioSessions;
using GcsAutomation.Application.SubformatResync;
using GcsAutomation.AutomationWorker.Orchestration;
using GcsAutomation.AutomationWorker.Services;
using GcsAutomation.Domain.Common;
using GcsAutomation.Domain.Customers;
using GcsAutomation.Domain.UpdateJobs;
using GcsAutomation.Infrastructure.Security;
using GcsAutomation.Infrastructure.StudioSessions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;

public sealed class PlaywrightEndToEndTests
{
    [Fact]
    public async Task Full_MockStudio_Chain_Runs_Login_Mfa_PreCheck_Backup_Subformat_RuleGroup_In_One_Isolated_Context()
    {
        var port = GetFreePort();
        var baseUrl = $"http://127.0.0.1:{port}/";
        var diagRoot = Path.Combine(Path.GetTempPath(), "gcs_pw_e2e_" + Guid.NewGuid().ToString("N"));
        using var server = StartUnifiedMockStudio(baseUrl);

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
                    EnvironmentName = "MockStudio-E2E",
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

            var credStore = new InMemoryVolatileCredentialStore(DataProtectionProvider.Create("E2E"));
            credStore.Store(jobId, "e2e.operator", "E2EPass!99", TimeSpan.FromMinutes(10));

            var urlValidator = new StudioUrlValidator(new SingleJobRepo(job), new EmptyConfigRepo(), config);
            var lockCoordinator = new EnvironmentLockCoordinator();

            // Verify environment lock blocks a competing job before the active job releases
            Assert.True(lockCoordinator.TryAcquire(envId, jobId, allowConcurrent: false));
            Assert.False(lockCoordinator.TryAcquire(envId, Guid.NewGuid(), allowConcurrent: false));
            lockCoordinator.Release(envId, jobId);

            await using var sessionManager = new PlaywrightBrowserSessionManager(config);
            var connExecutor = new StudioConnectionExecutor(sessionManager, credStore, urlValidator, lockCoordinator);

            var loginSelectors = new StudioLoginSelectorProfile
            {
                UsernameSelector = "#username",
                PasswordSelector = "#password",
                SubmitSelector = "#btnLogin",
                MfaIndicatorSelector = "#mfa-challenge",
                AuthenticatedHomeSelector = "#studio-home",
                ExpectedPageTitleContains = "MockStudio"
            };

            // 1. Login -> MFA Pause -> Secrets cleared
            var login = await connExecutor.ExecuteLoginAsync(jobId, envId, false, baseUrl + "login", loginSelectors, headless: true);
            Assert.Equal(StudioSessionState.AwaitingMfa, login.ResultingState);
            Assert.Null(credStore.Retrieve(jobId));

            var page = sessionManager.GetActivePage(jobId)!;
            await page.FillAsync("#otp", "654321");
            await page.ClickAsync("#btnVerifyMfa");
            await page.WaitForSelectorAsync("#studio-home");

            var resumed = await connExecutor.ResumeAfterManualMfaAsync(jobId, envId, loginSelectors);
            Assert.Equal(StudioSessionState.Authenticated, resumed.ResultingState);

            // 2. Pre-Check on active session
            await page.GotoAsync(baseUrl + "precheck");
            var preCheckExecutor = new PreCheckExecutor(sessionManager);
            var preCheck = await preCheckExecutor.InspectStudioAsync(jobId, new PreCheckSelectorProfile
            {
                VersionTextSelector = "#version-text",
                PatchTextSelector = "#patch-text",
                ChemAdvisorQuarterSelector = "#chem-quarter",
                SubformatRegionOptionSelector = ".subformat-entry",
                RuleGroupEntrySelector = ".rg-entry"
            });
            Assert.True(preCheck.StudioVersionAccessible);
            Assert.Equal("8.12", preCheck.DetectedStudioVersion);
            Assert.Contains(preCheck.SubformatEntries, e => e.RegionCodeOrName == "EU");
            Assert.Contains(preCheck.SubformatEntries, e => e.RegionCodeOrName == "Japan");

            // 3. Template Backup in Power Designer
            await page.GotoAsync(baseUrl + "powerdesigner");
            var backupExecutor = new TemplateBackupExecutor(sessionManager);
            var backupOutcome = await backupExecutor.ExecuteRegionBackupAsync(
                jobId,
                "EU",
                new BackupSopPolicy("OLDGHS", "Old_GHS_", "yy/MM/dd", "GHS (Authoring)"),
                new PowerDesignerSelectorProfile
                {
                    RegionSelectSelector = "#region-select",
                    NewSubformatButtonSelector = "#btn-new-subformat",
                    BackupCodeInputSelector = "#backup-code",
                    DescriptionInputSelector = "#backup-desc",
                    CopyFromTemplateSelector = "#copy-from",
                    CreateAllSectionsButtonSelector = "#btn-create-all",
                    SaveButtonSelector = "#btn-save",
                    BackupVerificationListSelector = "#backup-list"
                });
            Assert.True(backupOutcome.IsVerifiedInStudio);

            // 4. Subformat & Rule Group import chain with Complete -> No Change verification
            var importSelectors = new ImportWorkflowSelectorProfile
            {
                RegionSelectSelector = "#imp-region",
                RowItemSelector = "tr.imp-row",
                RowActionCellSelector = "td.imp-action",
                ForceResyncButtonSelector = "button.btn-force",
                SelectRecordCheckboxOrLinkSelector = "button.btn-open",
                CheckAllRebuildButtonSelector = "#btn-rebuild",
                CheckAllUseExistingButtonSelector = "#btn-existing",
                CompleteButtonSelector = "#btn-complete",
                ImportStatusTextSelector = "#import-status",
                NextButtonSelector = "#btn-next",
                BackToImportContentButtonSelector = "#btn-back"
            };

            await page.GotoAsync(baseUrl + "subformat");
            var subExec = new SubformatResyncExecutor(sessionManager);
            var subInspect = await subExec.InspectRegionItemAsync(jobId, "EU", SubformatItemType.Supplement, "Supplement", importSelectors);
            Assert.Equal("No Change", subInspect.ObservedAction);
            var subOutcome = await subExec.PerformForceResyncAndImportAsync(
                jobId, Guid.NewGuid(), "EU", "Supplement", true, true, importSelectors);
            Assert.Equal("Complete", subOutcome.ImportStatus);
            Assert.Equal("No Change", subOutcome.FinalAction);

            await page.GotoAsync(baseUrl + "rulegroup");
            var rgExec = new RuleGroupResyncExecutor(sessionManager);
            Assert.Equal("No Change", await rgExec.InspectRuleGroupActionAsync(jobId, "EU", "EU Standard Rules", importSelectors));
            var rgOutcome = await rgExec.PerformForceResyncAndImportAsync(
                jobId, Guid.NewGuid(), "EU", "EU Standard Rules", true, true, importSelectors);
            Assert.Equal("Complete", rgOutcome.ImportStatus);
            Assert.Equal("No Change", rgOutcome.FinalAction);

            await connExecutor.CloseAndReleaseAsync(jobId, envId);
            Assert.Null(sessionManager.GetActivePage(jobId));
        }
        finally
        {
            if (Directory.Exists(diagRoot)) Directory.Delete(diagRoot, recursive: true);
        }
    }

    private static IDisposable StartUnifiedMockStudio(string prefix)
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
                try { ctx = await listener.GetContextAsync(); }
                catch { break; }

                var path = ctx.Request.Url?.AbsolutePath.ToLowerInvariant() ?? "/";
                string html = path switch
                {
                    "/precheck" => """
                        <!doctype html><html><head><title>MockStudio PreCheck</title></head><body>
                          <span id="version-text">8.12</span><span id="patch-text">P4</span>
                          <span id="chem-quarter">2026Q2</span>
                          <ul><li class="subformat-entry">EU</li><li class="subformat-entry">Japan</li><li class="subformat-entry">Global</li></ul>
                          <ul><li class="rg-entry">EU Standard Rules</li><li class="rg-entry">Transportation</li></ul>
                        </body></html>
                        """,
                    "/powerdesigner" => """
                        <!doctype html><html><head><title>MockStudio Power Designer</title></head><body>
                          <select id="region-select"><option>EU</option></select>
                          <button id="btn-new-subformat" type="button">New Subformat</button>
                          <input id="backup-code" /><input id="backup-desc" />
                          <select id="copy-from"><option>GHS (Authoring)</option></select>
                          <button id="btn-create-all" type="button">Create All</button>
                          <button id="btn-save" type="button" onclick="document.getElementById('backup-list').innerText=document.getElementById('backup-code').value + ' ' + document.getElementById('backup-desc').value">Save</button>
                          <div id="backup-list"></div>
                        </body></html>
                        """,
                    "/subformat" or "/rulegroup" => """
                        <!doctype html><html><head><title>MockStudio Import</title></head><body>
                          <select id="imp-region"><option>EU</option></select>
                          <table>
                            <tr class="imp-row">
                              <td>Supplement</td>
                              <td class="imp-action" id="act">No Change</td>
                              <td><button class="btn-force" type="button" onclick="document.getElementById('act').innerText='Import'">Force Resync</button></td>
                              <td><button class="btn-open" type="button" onclick="document.getElementById('imp').style.display='block'">Open</button></td>
                            </tr>
                            <tr class="imp-row">
                              <td>EU Standard Rules</td>
                              <td class="imp-action" id="act2">No Change</td>
                              <td><button class="btn-force" type="button" onclick="document.getElementById('act2').innerText='Import'">Force Resync</button></td>
                              <td><button class="btn-open" type="button" onclick="document.getElementById('imp').style.display='block'">Open</button></td>
                            </tr>
                          </table>
                          <div id="imp" style="display:none">
                            <button id="btn-rebuild" type="button" onclick="confirm('Rebuild?')">Check All Rebuild</button>
                            <button id="btn-existing" type="button">Check All Use Existing</button>
                            <button id="btn-complete" type="button" onclick="document.getElementById('import-status').innerText='Complete'">Complete</button>
                            <span id="import-status"></span>
                            <button id="btn-next" type="button">Next</button>
                            <button id="btn-back" type="button" onclick="document.getElementById('act').innerText='No Change'; document.getElementById('act2').innerText='No Change'; document.getElementById('imp').style.display='none'">Back</button>
                          </div>
                        </body></html>
                        """,
                    _ => """
                        <!doctype html><html><head><title>MockStudio Login</title></head><body>
                          <div id="login-view">
                            <input id="username" /><input id="password" type="password" />
                            <button id="btnLogin" type="button" onclick="document.getElementById('login-view').style.display='none'; document.getElementById('mfa-challenge').style.display='block'">Sign In</button>
                          </div>
                          <div id="mfa-challenge" style="display:none">
                            <input id="otp" /><button id="btnVerifyMfa" type="button" onclick="document.getElementById('mfa-challenge').style.display='none'; document.getElementById('studio-home').style.display='block'">Verify MFA</button>
                          </div>
                          <div id="studio-home" style="display:none">Welcome to MockStudio Home</div>
                        </body></html>
                        """
                };

                var bytes = Encoding.UTF8.GetBytes(html);
                ctx.Response.ContentType = "text/html; charset=utf-8";
                ctx.Response.ContentLength64 = bytes.Length;
                await ctx.Response.OutputStream.WriteAsync(bytes);
                ctx.Response.Close();
            }
        }, cts.Token);

        return new Handle(listener, cts);
    }

    private static int GetFreePort()
    {
        using var tcp = new TcpListener(IPAddress.Loopback, 0);
        tcp.Start();
        return ((IPEndPoint)tcp.LocalEndpoint).Port;
    }

    private sealed class Handle(HttpListener listener, CancellationTokenSource cts) : IDisposable
    {
        public void Dispose() { cts.Cancel(); listener.Close(); cts.Dispose(); }
    }

    private sealed class SingleJobRepo(UpdateJob job) : IUpdateJobRepository
    {
        public Task<UpdateJob?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(id == job.Id ? job : null);
        public Task<IReadOnlyList<UpdateJob>> ListRecentAsync(int take, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<UpdateJob>>([job]);
        public Task<bool> HasActiveJobForEnvironmentAsync(Guid customerEnvironmentId, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task AddAsync(UpdateJob j, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class EmptyConfigRepo : IWorkflowConfigurationRepository
    {
        public Task<IReadOnlyList<WorkflowConfiguration>> ListActiveAsync(string? category = null, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<WorkflowConfiguration>>([]);
        public Task<WorkflowConfiguration?> GetByKeyAsync(string category, string configKey, CancellationToken cancellationToken = default) => Task.FromResult<WorkflowConfiguration?>(null);
        public Task UpsertAsync(WorkflowConfiguration configuration, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
