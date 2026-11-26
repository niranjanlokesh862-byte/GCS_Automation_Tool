namespace GcsAutomation.AutomationTests;

using System.Net;
using System.Net.Sockets;
using System.Text;
using GcsAutomation.Application.SubformatResync;
using GcsAutomation.AutomationWorker.Orchestration;
using GcsAutomation.AutomationWorker.Services;
using GcsAutomation.Domain.Common;
using Microsoft.Extensions.Configuration;

public sealed class PlaywrightSubformatTests
{
    [Fact]
    public async Task SubformatExecutor_Requires_ForceResync_Approval_And_Verifies_Complete_To_NoChange()
    {
        var port = GetFreePort();
        var baseUrl = $"http://127.0.0.1:{port}/";
        var diagRoot = Path.Combine(Path.GetTempPath(), "gcs_pw_sf_" + Guid.NewGuid().ToString("N"));
        using var server = StartMockSubformatStudio(baseUrl);

        try
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Storage:EvidenceArtifactsRoot"] = diagRoot
                })
                .Build();

            await using var sessionManager = new PlaywrightBrowserSessionManager(config);
            var jobId = Guid.NewGuid();
            var page = await sessionManager.OpenIsolatedSessionAsync(jobId, headless: true);
            await page.GotoAsync(baseUrl);

            var selectors = new ImportWorkflowSelectorProfile
            {
                RegionSelectSelector = "#sf-region",
                DescriptionFilterInputSelector = "#sf-filter",
                FilterApplyButtonSelector = "#sf-apply",
                RowItemSelector = "tr.sf-row",
                RowActionCellSelector = "td.sf-action",
                ForceResyncButtonSelector = "button.btn-force",
                SelectRecordCheckboxOrLinkSelector = "button.btn-open",
                CheckAllRebuildButtonSelector = "#btn-rebuild",
                CheckAllUseExistingButtonSelector = "#btn-existing",
                CompleteButtonSelector = "#btn-complete",
                ImportStatusTextSelector = "#import-status",
                NextButtonSelector = "#btn-next",
                BackToImportContentButtonSelector = "#btn-back"
            };

            var executor = new SubformatResyncExecutor(sessionManager);

            // 1. Japan is strictly rejected
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                executor.InspectRegionItemAsync(jobId, "Japan", SubformatItemType.Supplement, "Supplement", selectors));

            // 2. Inspect EU Supplement -> initially shows No Change
            var inspect = await executor.InspectRegionItemAsync(jobId, "EU", SubformatItemType.Supplement, "Supplement", selectors);
            Assert.True(inspect.IsPresentInStudio);
            Assert.Equal("No Change", inspect.ObservedAction);

            // 3. Unapproved Force Resync is blocked
            var recordId = Guid.NewGuid();
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                executor.PerformForceResyncAndImportAsync(jobId, recordId, "EU", "Supplement", true, false, selectors));

            // 4. Approved Force Resync -> Action transitions to Import -> Check All Rebuild (confirm dialog) -> Use Existing -> Complete -> Back -> No Change
            var outcome = await executor.PerformForceResyncAndImportAsync(
                jobId, recordId, "EU", "Supplement", true, true, selectors);

            Assert.Equal("Import", outcome.ActionAfterForceResync);
            Assert.Equal("Complete", outcome.ImportStatus);
            Assert.Equal("No Change", outcome.FinalAction);
            Assert.False(outcome.IsDisconnectedOrInterrupted);
            Assert.NotNull(outcome.EvidenceRelativePath);
            Assert.True(File.Exists(outcome.EvidenceRelativePath));
        }
        finally
        {
            if (Directory.Exists(diagRoot))
            {
                Directory.Delete(diagRoot, recursive: true);
            }
        }
    }

    private static IDisposable StartMockSubformatStudio(string prefix)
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
                    <!doctype html><html><head><title>MockStudio Subformat</title></head><body>
                      <select id="sf-region"><option>EU</option></select>
                      <input id="sf-filter" />
                      <button id="sf-apply" type="button">Filter</button>
                      <table id="sf-grid">
                        <tr class="sf-row">
                          <td>Supplement</td>
                          <td class="sf-action" id="row-action">No Change</td>
                          <td><button class="btn-force" type="button" onclick="document.getElementById('row-action').innerText='Import'">Force Resync</button></td>
                          <td><button class="btn-open" type="button" onclick="document.getElementById('import-panel').style.display='block'">Open</button></td>
                        </tr>
                      </table>
                      <div id="import-panel" style="display:none">
                        <button id="btn-rebuild" type="button" onclick="confirm('Rebuild selected items?')">Check All Rebuild</button>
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
