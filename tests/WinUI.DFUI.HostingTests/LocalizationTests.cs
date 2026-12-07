using System.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Windows.Globalization;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Localization;

namespace WinUI.DFUI.HostingTests;

[TestClass, DoNotParallelize]
public sealed class LocalizationTests
{
    [TestMethod]
    public async Task ExistingCatalogsFollowLanguageOverrideInBothDirections()
    {
        string directory = Path.Combine(Path.GetTempPath(), "dfui-localization-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        string report = Path.Combine(directory, "result.txt");
        try
        {
            // MRT Core rejects clearing an empty override. A child process isolates
            // the global language state instead of altering later tests' context.
            var start = new ProcessStartInfo(Path.ChangeExtension(typeof(LocalizationTests).Assembly.Location, ".exe"))
            { UseShellExecute = false, CreateNoWindow = true };
            start.ArgumentList.Add("--verify-localization-roundtrip"); start.ArgumentList.Add(report);
            using var child = Process.Start(start) ?? throw new InvalidOperationException("Localization child did not start.");
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            await child.WaitForExitAsync(timeout.Token);
            Assert.AreEqual(0, child.ExitCode, File.Exists(report) ? File.ReadAllText(report) : "No localization report.");
            Assert.AreEqual("PASS", File.ReadAllText(report));
        }
        finally { Directory.Delete(directory, recursive: true); }
    }
    internal static void VerifyInChild()
    {
        // Reuse the same catalog objects; rebuilding them would hide stale contexts.
        foreach (bool chinese in new[] { false, true, false, true })
        {
            ApplicationLanguages.PrimaryLanguageOverride = chinese ? "zh-CN" : "en-US";
            Assert.AreEqual(chinese ? "工作台已就绪" : "Workbench ready", DfuiStringCatalog.Core.Get("StartupReady"));
            Assert.AreEqual(chinese ? "关闭通知" : "Dismiss notification", ControlsText.Get("NotificationDismiss"));
            Assert.AreEqual(chinese ? "通知中心" : "Notification center", ControlsText.Get("NotificationCenterName"));
            Assert.AreEqual(chinese ? "运行任务" : "Runtime tasks", ControlsText.Get("TaskPanelName"));
            Assert.AreEqual(chinese ? "降序" : "descending", ControlsText.Get("TableDescending"));
            Assert.AreEqual(chinese ? "正在加载" : "Loading", ControlsText.Get("StateBusyTitle"));
        }
    }
}
