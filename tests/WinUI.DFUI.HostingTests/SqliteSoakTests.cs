using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Soak;

namespace WinUI.DFUI.HostingTests;

[TestClass]
public sealed class SqliteSoakTests
{
    [TestMethod]
    public async Task RepeatedProductionWritesRetainAuditsAndReuseTelemetrySpaceWithinMemoryBounds()
    {
        string directory = Path.Combine(Path.GetTempPath(), "dfui-storage-soak-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
            var result = await SqliteRetentionSoak.RunAsync(directory, timeout.Token).ConfigureAwait(false);
            Assert.AreEqual("PASS", result.Result); Assert.AreEqual(12, result.Rounds);
            Console.WriteLine("SOAK SQLite " + JsonSerializer.Serialize(result));
        }
        finally { SqliteConnection.ClearAllPools(); if (Directory.Exists(directory)) Directory.Delete(directory, true); }
    }
}
