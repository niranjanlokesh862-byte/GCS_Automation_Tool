namespace GcsAutomation.AutomationTests;

using System.Net;
using System.Net.Sockets;
using System.Text;
using GcsAutomation.Application.PreChecks;
using GcsAutomation.AutomationWorker.Orchestration;
using GcsAutomation.AutomationWorker.Services;
using Microsoft.Extensions.Configuration;

public sealed class PlaywrightPreCheckTests
{
    [Fact]
    public async Task PreCheckExecutor_Reads_Studio_Version_ChemAdvisor_And_Regions_From_MockStudio()
    {
        var port = GetFreePort();
        var baseUrl = $"http://127.0.0.1:{port}/";
        using var server = StartMockStudio(baseUrl);

        var config = new ConfigurationBuilder().Build();
        await using var sessionManager = new PlaywrightBrowserSessionManager(config);
        var jobId = Guid.NewGuid();
        var page = await sessionManager.OpenIsolatedSessionAsync(jobId, headless: true);
        await page.GotoAsync(baseUrl);

        var selectors = new PreCheckSelectorProfile
        {
            VersionTextSelector = "#studio-version",
            PatchTextSelector = "#studio-patch",
            ChemAdvisorQuarterSelector = "#chemadvisor-quarter",
            SubformatRegionOptionSelector = ".subformat-region",
            RuleGroupEntrySelector = ".rulegroup-entry"
        };

        var executor = new PreCheckExecutor(sessionManager);
        var obs = await executor.InspectStudioAsync(jobId, selectors);

        Assert.True(obs.StudioVersionAccessible);
        Assert.Equal("8.14.2", obs.DetectedStudioVersion);
        Assert.Equal("Patch-4", obs.DetectedStudioPatch);
        Assert.True(obs.ChemAdvisorAccessible);
        Assert.Equal("2026Q4", obs.DetectedChemAdvisorQuarter);
        Assert.True(obs.SubformatScreenAccessible);
        Assert.Equal(3, obs.SubformatEntries.Count);
        Assert.True(obs.RuleGroupScreenAccessible);
        Assert.Equal(2, obs.RuleGroupEntries.Count);

        await sessionManager.CloseSessionAsync(jobId);
    }

    private static IDisposable StartMockStudio(string prefix)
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
                    <!doctype html><html><head><title>MockStudio PreCheck</title></head><body>
                      <span id="studio-version">8.14.2</span>
                      <span id="studio-patch">Patch-4</span>
                      <span id="chemadvisor-quarter">2026Q4</span>
                      <ul>
                        <li class="subformat-region">EU</li>
                        <li class="subformat-region">Japan</li>
                        <li class="subformat-region">PCND</li>
                      </ul>
                      <ul>
                        <li class="rulegroup-entry">EU</li>
                        <li class="rulegroup-entry">Transportation</li>
                      </ul>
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
        public void Dispose()
        {
            cts.Cancel();
            listener.Close();
            cts.Dispose();
        }
    }
}
