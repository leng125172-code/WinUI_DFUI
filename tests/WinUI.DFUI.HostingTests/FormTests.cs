// ============================================================================
// 文件名称 / File Name   : FormTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 Form 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for Form.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对表单输入与校验。
//                          Checks form input and validation using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Samples.Legacy.Forms;
namespace WinUI.DFUI.HostingTests;
/// <summary>
/// 验证 Form 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for Form.</para>
/// </summary>
[TestClass]
public sealed class FormTests
{
    private sealed class Store : IDeviceSettingsStore
    {
        /// <summary>
        /// 将 FormTests 的相关字段作为一组传递，保留同一次调用的上下文。
        /// <para>Carries related FormTests fields together for a single invocation.</para>
        /// </summary>
        /// <param name="Code">本次调用的 Code 输入，按 string 约定处理。 / string input for code in this operation.</param>
        /// <param name="Token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <param name="Result">本次调用的 Result 输入，按 TaskCompletionSource&lt;bool&gt; 约定处理。 / TaskCompletionSource&lt;bool&gt; input for result in this operation.</param>
        public sealed record Validation(string Code, CancellationToken Token, TaskCompletionSource<bool> Result);
        /// <summary>
        /// 将 FormTests 的相关字段作为一组传递，保留同一次调用的上下文。
        /// <para>Carries related FormTests fields together for a single invocation.</para>
        /// </summary>
        /// <param name="Settings">本次调用的 Settings 输入，按 DeviceSettings 约定处理。 / DeviceSettings input for settings in this operation.</param>
        /// <param name="SimulateFailure">本次调用的 SimulateFailure 输入，按 bool 约定处理。 / bool input for simulate failure in this operation.</param>
        /// <param name="Token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <param name="Result">本次调用的 Result 输入，按 TaskCompletionSource&lt;bool&gt; 约定处理。 / TaskCompletionSource&lt;bool&gt; input for result in this operation.</param>
        public sealed record Save(DeviceSettings Settings, bool SimulateFailure, CancellationToken Token, TaskCompletionSource<bool> Result);
        /// <summary>
        /// 记录 Store 场景中的 Validations，用于核对预期和实际行为。
        /// <para>Captures validations for comparing expected and observed behavior in Store.</para>
        /// </summary>
        public List<Validation> Validations { get; } = [];
        /// <summary>
        /// 记录 Store 场景中的 Saves，用于核对预期和实际行为。
        /// <para>Captures saves for comparing expected and observed behavior in Store.</para>
        /// </summary>
        public List<Save> Saves { get; } = [];
        /// <summary>
        /// 记录 Store 场景中的 ImmediateValidation，用于核对预期和实际行为。
        /// <para>Captures immediate validation for comparing expected and observed behavior in Store.</para>
        /// </summary>
        public bool? ImmediateValidation { get; set; }
        /// <summary>
        /// 供 Store 在处理 Immediate Save 条件时选择分支，状态变化后需重新判断。
        /// <para>Branch condition for immediate save in Store. Re-evaluate after a state change.</para>
        /// </summary>
        public bool ImmediateSave { get; set; }
        /// <summary>
        /// 在 Store 中核对 Is Code Available 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the is code available scenario in Store within the supplied test conditions.</para>
        /// </summary>
        /// <param name="code">传给 IsCodeAvailableAsync 的 string 输入。 / string input to IsCodeAvailableAsync.</param>
        /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>异步完成后提供 IsCodeAvailableAsync 的处理结果。 / Await for the result of is code available.</returns>
        public Task<bool> IsCodeAvailableAsync(string code, CancellationToken token)
        {
            if (ImmediateValidation is { } value) return Task.FromResult(value);
            var result = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously); Validations.Add(new(code, token, result)); return result.Task;
        }
        /// <summary>
        /// 在 Store 中核对 Save 的执行结果，断言仅覆盖本次测试条件。
        /// <para>Checks the save scenario in Store within the supplied test conditions.</para>
        /// </summary>
        /// <param name="settings">传给 SaveAsync 的 DeviceSettings 输入。 / DeviceSettings input to SaveAsync.</param>
        /// <param name="simulateFailure">传给 SaveAsync 的 bool 输入。 / bool input to SaveAsync.</param>
        /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
        /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
        public Task SaveAsync(DeviceSettings settings, bool simulateFailure, CancellationToken token)
        {
            var result = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously); Saves.Add(new(settings, simulateFailure, token, result));
            if (ImmediateSave) result.SetResult(true); return result.Task;
        }
    }
    private static async Task Until(Func<bool> condition)
    { using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(3)); while (!condition()) await Task.Delay(10, timeout.Token); }
    /// <summary>
    /// 检查 Form 场景结束时 <c>vm.CanEdit &amp;&amp; vm.CanSave</c> 为真。
    /// <para>Checks that Local Form Rules Report Every Field Without Calling Store. The final condition <c>vm.CanEdit &amp;&amp; vm.CanSave</c> must be true.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task LocalFormRulesReportEveryFieldWithoutCallingStore()
    {
        var store = new Store(); var vm = new DeviceFormViewModel(store) { Name = " ", Code = "invalid", IntervalText = "NaN" };
        await vm.SaveAsync(); Assert.AreEqual(3, vm.Errors.Count); Assert.AreEqual(FormSaveState.Error, vm.State);
        Assert.IsFalse(string.IsNullOrEmpty(vm.NameError)); Assert.IsFalse(string.IsNullOrEmpty(vm.CodeError)); Assert.IsFalse(string.IsNullOrEmpty(vm.IntervalError));
        Assert.AreEqual(0, store.Validations.Count); Assert.AreEqual(0, store.Saves.Count); Assert.IsTrue(vm.CanEdit && vm.CanSave);
    }
    /// <summary>
    /// 验证 FormTests 的场景 UnavailableFormCodeStopsSaveAndSuccessfulRetryBecomesBaseline，核对触发条件和可观察结果。
    /// <para>Checks that unavailable Form Code Stops Save And Successful Retry Becomes Baseline.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task UnavailableFormCodeStopsSaveAndSuccessfulRetryBecomesBaseline()
    {
        var store = new Store { ImmediateValidation = false, ImmediateSave = true }; var vm = new DeviceFormViewModel(store) { Code = "USED" };
        await vm.SaveAsync(); Assert.IsTrue(vm.HasErrors); Assert.AreEqual(0, store.Saves.Count);
        store.ImmediateValidation = true; vm.Code = "LINE-B"; vm.Name = "  New device  "; await vm.SaveAsync();
        Assert.AreEqual(FormSaveState.Saved, vm.State); Assert.IsFalse(vm.IsDirty || vm.HasErrors); Assert.AreEqual("New device", vm.Name);
        vm.Name = "Discard"; vm.Cancel(); Assert.AreEqual("New device", vm.Name); Assert.AreEqual("LINE-B", vm.Code);
    }
    /// <summary>
    /// 检查 Form 场景结束时 <c>vm.IsDirty</c> 为假。
    /// <para>Checks that Form Cancel Restores Baseline And Rejects Late Validation. The final condition <c>vm.IsDirty</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task FormCancelRestoresBaselineAndRejectsLateValidation()
    {
        var store = new Store(); var vm = new DeviceFormViewModel(store) { Code = "SLOW" }; var pending = vm.SaveAsync();
        Assert.IsTrue(vm.IsBusy && !vm.CanEdit && !vm.CanSave && vm.CanCancel); vm.Cancel(); Assert.IsTrue(store.Validations[0].Token.IsCancellationRequested);
        store.Validations[0].Result.SetResult(true); await pending;
        Assert.AreEqual(FormSaveState.Canceled, vm.State); Assert.AreEqual("LINE-A", vm.Code); Assert.AreEqual(0, store.Saves.Count); Assert.IsFalse(vm.IsDirty);
    }
    /// <summary>
    /// 验证 FormTests 的场景 OldFormValidationFailureCannotReplaceNewerSavedState，核对触发条件和可观察结果。
    /// <para>Checks that old Form Validation Failure Cannot Replace Newer Saved State.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task OldFormValidationFailureCannotReplaceNewerSavedState()
    {
        var store = new Store { ImmediateSave = true }; var vm = new DeviceFormViewModel(store) { Code = "OLD" }; var old = vm.SaveAsync(); vm.Cancel();
        store.ImmediateValidation = true; vm.Code = "NEW"; await vm.SaveAsync(); store.Validations[0].Result.SetException(new IOException("late")); await old;
        Assert.AreEqual(FormSaveState.Saved, vm.State); Assert.IsFalse(vm.HasErrors); StringAssert.Contains(vm.SavedSummary, "NEW");
    }
    /// <summary>
    /// 验证 FormTests 的场景 LeavingFormRejectsLateSaveAndPreservesDraftOnReturn，核对触发条件和可观察结果。
    /// <para>Checks that leaving Form Rejects Late Save And Preserves Draft On Return.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task LeavingFormRejectsLateSaveAndPreservesDraftOnReturn()
    {
        var store = new Store { ImmediateValidation = true }; var vm = new DeviceFormViewModel(store) { Name = "Draft" }; var pending = vm.SaveAsync();
        Assert.AreEqual(1, store.Saves.Count); vm.Deactivate(null!); Assert.IsTrue(store.Saves[0].Token.IsCancellationRequested);
        store.Saves[0].Result.SetResult(true); await pending; Assert.AreEqual(FormSaveState.Canceled, vm.State); StringAssert.Contains(vm.SavedSummary, "装配线 A");
        Assert.IsFalse(vm.CanEdit || vm.CanSave); vm.Activate(null!); Assert.IsTrue(vm.CanEdit && vm.IsDirty); Assert.AreEqual("Draft", vm.Name);
    }
    /// <summary>
    /// 在 Form 场景下核对 <c>store.Saves.Count</c>，期望结果为 <c>1</c>。
    /// <para>Checks that Repeated Form Submit During Validation Does Not Duplicate Save by comparing <c>store.Saves.Count</c> with <c>1</c>.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task RepeatedFormSubmitDuringValidationDoesNotDuplicateSave()
    {
        var store = new Store { ImmediateSave = true }; var vm = new DeviceFormViewModel(store); var pending = vm.SaveAsync(); await vm.SaveAsync();
        Assert.AreEqual(1, store.Validations.Count); store.Validations[0].Result.SetResult(true); await pending; Assert.AreEqual(1, store.Saves.Count);
    }
    /// <summary>
    /// 检查 Form 场景结束时 <c>vm.IsDirty || vm.HasErrors</c> 为假。
    /// <para>Checks that Form Save Failure Retains Draft And Baseline For Retry. The final condition <c>vm.IsDirty || vm.HasErrors</c> must be false.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task FormSaveFailureRetainsDraftAndBaselineForRetry()
    {
        var store = new Store { ImmediateValidation = true }; var vm = new DeviceFormViewModel(store) { Name = "Changed", SimulateSaveFailure = true }; var pending = vm.SaveAsync();
        Assert.IsTrue(store.Saves[0].SimulateFailure); store.Saves[0].Result.SetException(new IOException("offline")); await pending;
        Assert.AreEqual(FormSaveState.Error, vm.State); Assert.IsTrue(vm.HasErrors && vm.CanSave && vm.IsDirty); StringAssert.Contains(vm.SavedSummary, "装配线 A"); Assert.AreEqual("Changed", vm.Name);
        store.ImmediateSave = true; vm.SimulateSaveFailure = false; await vm.SaveAsync(); Assert.AreEqual(FormSaveState.Saved, vm.State); Assert.IsFalse(vm.IsDirty || vm.HasErrors);
    }
    /// <summary>
    /// 验证 FormTests 的场景 EditingFormDuringSaveInvalidatesOldAcknowledgement，核对触发条件和可观察结果。
    /// <para>Checks that editing Form During Save Invalidates Old Acknowledgement.</para>
    /// </summary>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    [TestMethod]
    public async Task EditingFormDuringSaveInvalidatesOldAcknowledgement()
    {
        var store = new Store { ImmediateValidation = true }; var vm = new DeviceFormViewModel(store) { Name = "Old draft" }; var old = vm.SaveAsync();
        vm.Name = "New draft"; Assert.IsTrue(store.Saves[0].Token.IsCancellationRequested); store.Saves[0].Result.SetResult(true); await old;
        Assert.AreEqual(FormSaveState.Idle, vm.State); Assert.AreEqual("New draft", vm.Name); StringAssert.Contains(vm.SavedSummary, "装配线 A");
        store.ImmediateSave = true; await vm.SaveAsync(); Assert.AreEqual(FormSaveState.Saved, vm.State); StringAssert.Contains(vm.SavedSummary, "New draft");
    }
}
