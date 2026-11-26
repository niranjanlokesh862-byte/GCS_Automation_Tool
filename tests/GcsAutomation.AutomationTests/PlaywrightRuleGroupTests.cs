namespace GcsAutomation.AutomationTests;

using System.Net;
using System.Net.Sockets;
using System.Text;
using GcsAutomation.Application.SubformatResync;
using GcsAutomation.AutomationWorker.Orchestration;
using GcsAutomation.AutomationWorker.Services;
using Microsoft.Extensions.Configuration;

public sealed class PlaywrightRuleGroupTests
{
    [Fact]
    public async Task RuleGroupExecutor_Blocks_Japan_And_Verifies_Complete_To_NoChange_On_MockStudio()
    {
        var port = GetFreePort();
        var baseUrl = $"http://127.0.0.1:{port}/";
        var diagRoot = Path.Combine(Path.GetTempPath(), "gcs_pw_rg_" + Guid.NewGuid().ToString("N"));
        using var server = StartMockRuleGroupStudio(baseUrl);

        try
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Storage:EvidenceArtifactsRoot"] = diagRoot })
                .Build();

            await using var sessionManager = new PlaywrightBrowserSessionManager(config);
            var jobId = Guid.NewGuid();
            var page = await sessionManager.OpenIsolatedSessionAsync(jobId, headless: true);
            await page.GotoAsync(baseUrl);

            var selectors = new ImportWorkflowSelectorProfile
            {
                RegionSelectSelector = "#rg-region",
                RowItemSelector = "tr.rg-row",
                RowActionCellSelector = "td.rg-action",
                ForceResyncButtonSelector = "button.btn-force",
                SelectRecordCheckboxOrLinkSelector = "button.btn-open",
                CheckAllRebuildButtonSelector = "#btn-rebuild",
                CheckAllUseExistingButtonSelector = "#btn-existing",
                CompleteButtonSelector = "#btn-complete",
                ImportStatusTextSelector = "#import-status",
                NextButtonSelector = "#btn-next",
                BackToImportContentButtonSelector = "#btn-back"
            };

            var executor = new RuleGroupResyncExecutor(sessionManager);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                executor.InspectRuleGroupActionAsync(jobId, "Japan", "Japan Rules", selectors));

            var action = await executor.InspectRuleGroupActionAsync(jobId, "EU", "EU Standard Rules", selectors);
            Assert.Equal("No Change", action);

            var outcome = await executor.PerformForceResyncAndImportAsync(
                jobId, Guid.NewGuid(), "EU", "EU Standard Rules", true, true, selectors);

            Assert.Equal("Import", outcome.ActionAfterForceResync);
            Assert.Equal("Complete", outcome.ImportStatus);
            Assert.Equal("No Change", outcome.FinalAction);
            Assert.NotNull(outcome.EvidenceRelativePath);
            Assert.True(File.Exists(outcome.EvidenceRelativePath));
        }
        finally
        {
            if (Directory.Exists(diagRoot)) Directory.Delete(diagRoot, recursive: true);
        }
    }

    private static IDisposable StartMockRuleGroupStudio(string prefix)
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

                const string html = """
                    <!doctype html><html><head><title>MockStudio Rule Group</title></head><body>
                      <select id="rg-region"><option>EU</option></select>
                      <table>
                        <tr class="rg-row">
                          <td>EU Standard Rules</td>
                          <td class="rg-action" id="row-action">No Change</td>
                          <td><button class="btn-force" type="button" onclick="document.getElementById('row-action').innerText='Import'">Force Resync</button></td>
                          <td><button class="btn-open" type="button" onclick="document.getElementById('import-panel').style.display='block'">Open</button></td>
                        </tr>
                      </table>
                      <div id="import-panel" style="display:none">
                        <button id="btn-rebuild" type="button" onclick="confirm('Rebuild?')">Check All Rebuild</button>
                        <button id="btn-existing" type="button">Check All Use Existing</button>
                        <button id="btn-complete" type="button" onclick="document.getElementById('import-status').innerText='Complete'">Complete</button>
                        <span id="import-status"></span>
                        <button id="btn-next" type="button">Next</button>
                        <button id="btn-back" type="button" onclick="document.getElementById('row-action').innerText='No Change'; document.getElementById('import-panel').style.display='none'">Back to Import Content</button>
                      </div>
                    </body></html>
                    """;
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
}
