using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.HostingTests;

[TestClass]
public sealed class WindowPlacementIntegrationTests
{
    [TestMethod]
    public async Task RealJsonStoreRoundTripsMultiplePlacementsInANewHost()
    {
        string directory = Path.Combine(Path.GetTempPath(), "dfui-placement-" + Guid.NewGuid().ToString("N"));
        var normal = new DfuiWindowPlacement(new(-1800, 100, 900, 700), true);
        var child = new DfuiWindowPlacement(new(200, 120, 600, 500), false);
        try
        {
            var builder = DfuiHost.CreateApplicationBuilder();
            builder.Services.ConfigureDfuiStorage(options => options.DataDirectory = directory);
            using (var host = builder.Build())
            {
                var placement = host.Services.GetRequiredService<DfuiWindowPlacementStore>();
                await placement.LoadAsync().ConfigureAwait(false);
                placement.Queue("main", normal); placement.Queue("telemetry", child);
                await placement.FlushAsync().ConfigureAwait(false);
                var config = (DfuiJsonConfigStore)host.Services.GetRequiredService<IDfuiConfigStore>();
                string original = await File.ReadAllTextAsync(config.FilePath).ConfigureAwait(false);
                // A future root schema would fail a disk read. Startup theme restoration
                // must instead reuse the snapshot that async placement loading committed.
                await File.WriteAllTextAsync(config.FilePath, "{\"schemaVersion\":2147483647}").ConfigureAwait(false);
                try { Assert.AreSame(config.Snapshot, config.ReadStartupSnapshot()); }
                finally { await File.WriteAllTextAsync(config.FilePath, original).ConfigureAwait(false); }
            }
            var next = DfuiHost.CreateApplicationBuilder();
            next.Services.ConfigureDfuiStorage(options => options.DataDirectory = directory);
            using var restarted = next.Build();
            var loaded = restarted.Services.GetRequiredService<DfuiWindowPlacementStore>();
            await loaded.LoadAsync().ConfigureAwait(false);
            Assert.AreEqual(normal, loaded.Get("main")); Assert.AreEqual(child, loaded.Get("telemetry"));
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }

    [TestMethod]
    public void RepeatedFrameworkRegistrationHasOneHostLocalPlacementStore()
    {
        var first = DfuiHost.CreateApplicationBuilder(); first.Services.AddWinUiDfui().AddWinUiDfui();
        var second = DfuiHost.CreateApplicationBuilder();
        using var host = first.Build(); using var other = second.Build();
        Assert.AreEqual(1, host.Services.GetServices<DfuiWindowPlacementStore>().Count());
        Assert.AreNotSame(host.Services.GetRequiredService<DfuiWindowPlacementStore>(), other.Services.GetRequiredService<DfuiWindowPlacementStore>());
        Assert.AreSame(host.Services.GetRequiredService<DfuiWindowManager>(), host.Services.GetRequiredService<IDfuiWindowManager>());
    }
}
