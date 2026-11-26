namespace GcsAutomation.AutomationTests;

using System.Net;
using System.Net.Sockets;
using System.Text;
using GcsAutomation.Application.Backups;
using GcsAutomation.AutomationWorker.Orchestration;
using GcsAutomation.AutomationWorker.Services;
using Microsoft.Extensions.Configuration;

public sealed class PlaywrightBackupTests
{
    [Fact]
    public async Task PowerDesignerExecutor_Creates_And_Verifies_Backup_On_MockStudio()
    {
        var port = GetFreePort();
        var baseUrl = $"http://127.0.0.1:{port}/";
        var diagRoot = Path.Combine(Path.GetTempPath(), "gcs_pw_bk_" + Guid.NewGuid().ToString("N"));
        using var server = StartMockPowerDesigner(baseUrl);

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

            var selectors = new PowerDesignerSelectorProfile
            {
                RegionSelectSelector = "#region-select",
                NewSubformatButtonSelector = "#btn-new-subformat",
                BackupCodeInputSelector = "#backup-code",
                DescriptionInputSelector = "#backup-desc",
                CopyFromTemplateSelector = "#copy-from",
                CreateAllSectionsButtonSelector = "#btn-create-all",
                SaveButtonSelector = "#btn-save",
                BackupVerificationListSelector = "#backup-list"
            };

            var policy = new BackupSopPolicy("OLDGHS", "Old_GHS_", "yy/MM/dd", "GHS (Authoring)");
            var executor = new TemplateBackupExecutor(sessionManager);

            var result = await executor.ExecuteRegionBackupAsync(jobId, "EU", policy, selectors);

            Assert.True(result.IsVerifiedInStudio);
            Assert.StartsWith("Old_GHS_", result.BackupDescription, StringComparison.Ordinal);
            Assert.NotNull(result.EvidenceRelativePath);
            Assert.True(File.Exists(result.EvidenceRelativePath));

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                executor.ExecuteRegionBackupAsync(jobId, "Japan", policy, selectors));
        }
        finally
        {
            if (Directory.Exists(diagRoot))
            {
                Directory.Delete(diagRoot, recursive: true);
            }
        }
    }

    private static IDisposable StartMockPowerDesigner(string prefix)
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
                    <!doctype html><html><head><title>MockStudio Power Designer</title></head><body>
                      <select id="region-select"><option>EU</option><option>US</option></select>
                      <button id="btn-new-subformat" type="button">New Subformat</button>
                      <input id="backup-code" />
                      <input id="backup-desc" />
                      <select id="copy-from"><option>GHS (Authoring)</option></select>
                      <button id="btn-create-all" type="button">Create All</button>
                      <button id="btn-save" type="button" onclick="document.getElementById('backup-list').innerText = document.getElementById('backup-code').value + ' ' + document.getElementById('backup-desc').value;">Save</button>
                      <div id="backup-list"></div>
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
