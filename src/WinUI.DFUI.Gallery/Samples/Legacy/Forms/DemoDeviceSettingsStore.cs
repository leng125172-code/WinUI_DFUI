// ============================================================================
// 文件名称 / File Name   : DemoDeviceSettingsStore.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Forms
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DeviceFormViewModel.cs 拆分 / Extracted from DeviceFormViewModel.cs
// 功能说明 / Description : 为 DeviceFormViewModel 提供 IsCodeAvailableAsync, SaveAsync 操作，调用范围由 DemoDeviceSettingsStore 限定。
//                          Provides IsCodeAvailableAsync, SaveAsync operations for DeviceFormViewModel through DemoDeviceSettingsStore.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 DeviceFormViewModel。
//                          Map view data and interaction results to DeviceFormViewModel.
// 关键约束 / Constraints : 草稿不能覆盖尚未确认的业务值。
//                          Keep draft input distinct from accepted values.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Forms;

/// <summary>
/// 在 DeviceFormViewModel 中隔离 DemoDeviceSettingsStore 的表单输入与校验。
/// <para>Isolates form input and validation for DemoDeviceSettingsStore within DeviceFormViewModel.</para>
/// </summary>
public sealed class DemoDeviceSettingsStore : IDeviceSettingsStore
{
    /// <summary>
    /// 在 DemoDeviceSettingsStore 中执行 Is Code Available，等待 Delay 返回后再继续后续处理。
    /// <para>Coordinates is code available in DemoDeviceSettingsStore, awaiting Delay before continuing.</para>
    /// </summary>
    /// <param name="code">传给 Delay 的 string 输入。 / string input to Delay.</param>
    /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>异步完成后提供 IsCodeAvailableAsync 的处理结果。 / Await for the result of is code available.</returns>
    public async Task<bool> IsCodeAvailableAsync(string code, CancellationToken token)
    { await Task.Delay(code == "SLOW" ? 1200 : 350, code == "SLOW" ? CancellationToken.None : token); return code != "USED"; }
    /// <summary>
    /// 在 DemoDeviceSettingsStore 中执行 Save，等待 Delay 返回后再继续后续处理。
    /// <para>Coordinates save in DemoDeviceSettingsStore, awaiting Delay before continuing.</para>
    /// </summary>
    /// <param name="settings">传给 SaveAsync 的 DeviceSettings 输入。 / DeviceSettings input to SaveAsync.</param>
    /// <param name="simulateFailure">传给 SaveAsync 的 bool 输入。 / bool input to SaveAsync.</param>
    /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="System.IO.IOException">不满足调用要求，触发条件包括 <c>simulateFailure</c>。 / Rejected when a guard holds, including <c>simulateFailure</c>.</exception>
    public async Task SaveAsync(DeviceSettings settings, bool simulateFailure, CancellationToken token)
    { await Task.Delay(650, token); if (simulateFailure) throw new IOException("模拟设备保存失败。"); }
}
