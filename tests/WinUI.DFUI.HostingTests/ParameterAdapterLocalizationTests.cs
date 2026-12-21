// ============================================================================
// 文件名称 / File Name   : ParameterAdapterLocalizationTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 ParameterAdapterLocalization 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for ParameterAdapterLocalization.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 通过独立用例核对多语言界面。
//                          Checks localized UI text using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Samples.Parameters;
using WinUI.DFUI.Parameters;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 ParameterAdapterLocalization 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for ParameterAdapterLocalization.</para>
/// </summary>
[TestClass]
public sealed class ParameterAdapterLocalizationTests
{
    private static Dictionary<string,string> Labels(string language)
    {
        using var stream = typeof(ParameterAdapterLocalizationTests).Assembly.GetManifestResourceStream("Dfui.LabLabels." + language + ".resw")!;
        return XElement.Load(stream).Elements("data").ToDictionary(e => (string)e.Attribute("name")!, e => e.Element("value")!.Value);
    }
    private static DfuiParameterWriteRequest Write(long revision = 1) => new("SIM-LINE-A", revision, Guid.NewGuid(), "ENG",
        new Dictionary<string,DfuiParameterValue> { ["cycle.interval"] = DfuiParameterValue.Number(40) });

    /// <summary>
    /// 在 ParameterAdapterLocalization 场景下核对 <c>snapshot.Revision</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Simulated Schema And Choice Labels Use The Requested Language Without Changing Values by comparing <c>snapshot.Revision</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task SimulatedSchemaAndChoiceLabelsUseTheRequestedLanguageWithoutChangingValues()
    {
        foreach (string locale in new[] { "en-US", "zh-CN" })
        {
            var text = Labels(locale); var auth = new Access(); var adapter = new DemoParameterAdapter(auth, auth, k => text[k]);
            var snapshot = await adapter.ReadAsync("SIM-LINE-A", default);
            var definitions = snapshot.Definitions.ToDictionary(d => d.Key);
            foreach (var (key, label) in new[] { ("cycle.interval", "Cycle"), ("pressure.target", "Pressure"), ("run.mode", "Mode"), ("inspection.enabled", "Inspection"), ("serial.number", "Serial") })
                Assert.AreEqual(text["LabParameter" + label], definitions[key].Label);
            CollectionAssert.AreEqual(new[] { text["LabParameterManual"], text["LabParameterAuto"] }, definitions["run.mode"].Options.Select(o => o.Label).ToArray());
            Assert.AreEqual(text["LabParameterReadOnly"], definitions["serial.number"].ReadOnlyReason);
            Assert.AreEqual(30m, snapshot.Values["cycle.interval"].NumericValue); Assert.AreEqual("manual", snapshot.Values["run.mode"].TextValue);
            Assert.AreEqual(1, snapshot.Revision);
        }
    }

    /// <summary>
    /// 验证 ParameterAdapterLocalizationTests 的场景 PermissionConflictAndLostConfirmationRetainTheirLocalizedMeaning，核对触发条件和可观察结果。
    /// <para>Checks that permission Conflict And Lost Confirmation Retain Their Localized Meaning.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task PermissionConflictAndLostConfirmationRetainTheirLocalizedMeaning()
    {
        foreach (string locale in new[] { "en-US", "zh-CN" })
        {
            var text = Labels(locale); var auth = new Access(); var adapter = new DemoParameterAdapter(auth, auth, k => text[k]);
            auth.Allowed = false;
            var denied = await adapter.WriteAsync(Write(), default);
            Assert.AreEqual(DfuiParameterWriteStatus.Rejected, denied.Status); Assert.AreEqual(text["LabParameterNoPermission"], denied.Message);
            auth.Allowed = true;
            var conflict = await adapter.WriteAsync(Write(2), default);
            Assert.AreEqual(DfuiParameterWriteStatus.Conflict, conflict.Status); Assert.AreEqual(text["LabParameterConflict"], conflict.Message);
            adapter.LoseNextConfirmation = true;
            var exception = await Assert.ThrowsExactlyAsync<IOException>(() => adapter.WriteAsync(Write(), default));
            Assert.AreEqual(text["LabParameterConfirmationLost"], exception.Message);
            var actual = await adapter.ReadAsync("SIM-LINE-A", default);
            Assert.AreEqual(2, actual.Revision); Assert.AreEqual(40m, actual.Values["cycle.interval"].NumericValue);
        }
    }

    private sealed class Access : IDfuiAuthService, IDfuiAuthorizationService
    {
        /// <summary>
        /// 供 Access 在处理 Allowed 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for allowed in Access. Re-evaluate after a state change.</para>
        /// </summary>
        public bool Allowed { get; set; } = true;
        /// <summary>
        /// 记录 Access 场景中的 CurrentSession，用于核对预期和实际行为。
        /// <para>Captures current session for comparing expected and observed behavior in Access.</para>
        /// </summary>
        public DfuiUserSession? CurrentSession => new("ENG", "Engineer", DfuiRole.Engineer, "Test", DateTimeOffset.UtcNow);
        /// <summary>
        /// 当前身份是否已通过认证，具体操作仍须授权。
        /// <para>Whether identity has been verified independently of authorization.</para>
        /// </summary>
        public bool IsAuthenticated => true;
        /// <summary>
        /// 当前交互受到锁定限制，恢复前须重新确认状态。
        /// <para>Interaction remains locked pending state verification.</para>
        /// </summary>
        public bool IsLocked => false;
        /// <summary>
        /// 在 Access 中核对 Has Role 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the has role scenario in Access within the supplied test conditions.</para>
        /// </summary>
        /// <param name="role">传给 HasRole 的 DfuiRole 输入。 / DfuiRole input to HasRole.</param>
        /// <returns>满足 HasRole 判定条件时为真。 / True when the has role condition holds.</returns>
        public bool HasRole(DfuiRole role) => Allowed && role <= DfuiRole.Engineer;
        /// <summary>
        /// 在 Access 中核对 Is Authorized 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the is authorized scenario in Access within the supplied test conditions.</para>
        /// </summary>
        /// <param name="role">传给 HasRole 的 DfuiRole 输入。省略时为 <c>DfuiRole.None</c>。 / DfuiRole input to HasRole. Defaults to <c>DfuiRole.None</c>.</param>
        /// <param name="permission">传给 IsAuthorized 的 string? 输入。省略时为 <c>null</c>。 / string? input to IsAuthorized. Defaults to <c>null</c>.</param>
        /// <returns>满足 IsAuthorized 判定条件时为真。 / True when the is authorized condition holds.</returns>
        public bool IsAuthorized(DfuiRole role = DfuiRole.None, string? permission = null) => permission == "Parameters.Write" && HasRole(role);
        /// <summary>
        /// 在 Access 的 Session Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
        /// <para>Notifies Access subscribers of Session Changed. Detach handlers when their owner exits.</para>
        /// </summary>
        public event EventHandler<DfuiUserSession?>? SessionChanged { add { } remove { } }
        /// <summary>
        /// 在 Access 的 Lock State Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
        /// <para>Notifies Access subscribers of Lock State Changed. Detach handlers when their owner exits.</para>
        /// </summary>
        public event EventHandler<bool>? LockStateChanged { add { } remove { } }
        /// <summary>
        /// 在 Access 中核对 Sign In 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the sign in scenario in Access within the supplied test conditions.</para>
        /// </summary>
        /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
        /// <param name="token">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
        /// <returns>异步完成后提供 SignInAsync 的处理结果。 / Await for the result of sign in.</returns>
        /// <exception cref="NotSupportedException">当前状态无法完成 SignInAsync 所要求的操作。 / The current state prevents completion of sign in async.</exception>
        public Task<DfuiLoginResult> SignInAsync(DfuiLoginRequest request, CancellationToken token = default) => throw new NotSupportedException();
        /// <summary>
        /// 在 Access 中核对 Lock 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the lock scenario in Access within the supplied test conditions.</para>
        /// </summary>
        public void Lock() => Allowed = false;
        /// <summary>
        /// 在 Access 中核对 Sign Out 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the sign out scenario in Access within the supplied test conditions.</para>
        /// </summary>
        public void SignOut() => Allowed = false;
    }
}
