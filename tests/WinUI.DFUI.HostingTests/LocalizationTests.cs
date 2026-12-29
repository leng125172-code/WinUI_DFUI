// ============================================================================
// 文件名称 / File Name   : LocalizationTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-29 Codex 验证固定只读参数与可写草稿 / Check fixed read-only parameters and writable drafts
// 功能说明 / Description : 验证 Localization 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for Localization.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 通过独立用例核对多语言界面。
//                          Checks localized UI text using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Windows.Globalization;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Localization;
using WinUI.DFUI.Parameters;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 Localization 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for Localization.</para>
/// </summary>
[TestClass, DoNotParallelize]
public sealed class LocalizationTests
{
    /// <summary>
    /// 验证 LocalizationTests 的场景 ExistingCatalogsFollowLanguageOverrideInBothDirections，核对触发条件和可观察结果。
    /// <para>Checks that existing Catalogs Follow Language Override In Both Directions.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 ExistingCatalogsFollowLanguageOverrideInBothDirections 所要求的操作。 / The current state prevents completion of existing catalogs follow language override in both directions.</exception>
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
            var readOnly = new DfuiParameterDraft(new("serial", "Serial", DfuiParameterKind.Text, isReadOnly: true, readOnlyReason: "FACTORY"), DfuiParameterValue.Text("A"));
            Assert.AreEqual(chinese ? "只读：FACTORY" : "Read-only: FACTORY", readOnly.Description);
            var count = new DfuiParameterDraft(new("count", "Count", DfuiParameterKind.Integer,
                minimum: 2, maximum: 2, step: 1, isReadOnly: true, readOnlyReason: "FACTORY"), DfuiParameterValue.Number(2));
            Assert.AreEqual(readOnly.Description, count.Description);
            var fixedValue = new DfuiParameterDraft(new("value", "Value", DfuiParameterKind.Decimal,
                "MPa", 0, 2, .1m, isReadOnly: true), DfuiParameterValue.Number(.5m));
            Assert.AreEqual(chinese ? "MPa · 参数为只读。" : "MPa · Parameter is read-only.", fixedValue.Description);
            var number = new DfuiParameterDefinition("pressure", "Pressure", DfuiParameterKind.Integer, "MPa", 0, 100, 1);
            Assert.AreEqual(chinese ? "需要数值。" : "A numeric value is required.", number.Validate(DfuiParameterValue.Boolean(true)));
            var draft = new DfuiParameterDraft(number, DfuiParameterValue.Number(35));
            draft.Text = "NaN";
            Assert.IsFalse(draft.TryGetValue(out _, out string error));
            Assert.AreEqual(chinese ? "请输入使用小数点的有效数值，不支持指数、NaN 或无穷大。" : "Enter an invariant decimal number (no exponent, NaN or Infinity).", error);
            using var session = new DfuiParameterEditSession(new LocalizedParameterAdapter(), "TEST", () => true, () => "TEST");
            Assert.AreEqual(chinese ? "请先读取设备参数。" : "Read the device before editing.", session.Status);
            session.SetActive(true); session.ReadAsync().GetAwaiter().GetResult();
            Assert.AreEqual(chinese ? "已读取设备修订 1。" : "Read device revision 1.", session.Status);
        }

        string folder = Path.Combine(Path.GetTempPath(), "dfui-language-service-" + Guid.NewGuid().ToString("N"));
        string preference = Path.Combine(folder, "ui-language.txt");
        try
        {
            var languages = new DfuiLanguageService(typeof(DfuiStringCatalog).Assembly,
                "Dfui.Strings.", preference, "en-US");
            CollectionAssert.AreEquivalent(new[] { "en-US", "zh-CN" },
                languages.AvailableLanguages.Select(language => language.Tag).ToArray());
            Assert.AreEqual("en-US", languages.CurrentLanguage);
            languages.SetLanguage("zh-CN");
            Assert.AreEqual("zh-CN", File.ReadAllText(preference));
            Assert.AreEqual("zh-CN", new DfuiLanguageService(typeof(DfuiStringCatalog).Assembly,
                "Dfui.Strings.", preference, null).CurrentLanguage);
            Assert.ThrowsExactly<ArgumentException>(() => languages.SetLanguage("de-DE"));
            Assert.AreEqual("zh-CN", File.ReadAllText(preference));
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true); }
    }
    private sealed class LocalizedParameterAdapter : IDfuiParameterAdapter
    {
        /// <inheritdoc />
        /// <remarks>
        /// 在 LocalizedParameterAdapter 中核对 Read 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the read scenario in LocalizedParameterAdapter within the supplied test conditions.</para>
        /// </remarks>
        public Task<DfuiParameterSnapshot> ReadAsync(string deviceId, CancellationToken token) => Task.FromResult(new DfuiParameterSnapshot("TEST", 1,
            [new("value", "Value", DfuiParameterKind.Integer, minimum: 0, maximum: 100, step: 1)], new Dictionary<string,DfuiParameterValue> { ["value"] = DfuiParameterValue.Number(35) }));
        /// <inheritdoc />
        /// <remarks>
        /// 在 LocalizedParameterAdapter 中核对 Write 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the write scenario in LocalizedParameterAdapter within the supplied test conditions.</para>
        /// </remarks>
        /// <exception cref="NotSupportedException">当前状态无法完成 WriteAsync 所要求的操作。 / The current state prevents completion of write async.</exception>
        public Task<DfuiParameterWriteResult> WriteAsync(DfuiParameterWriteRequest request, CancellationToken token) => throw new NotSupportedException();
    }
}
