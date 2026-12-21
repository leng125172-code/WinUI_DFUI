// ============================================================================
// 文件名称 / File Name   : ShortcutProbeState.cs
// 项目/模块 / Module      : WinUI.DFUI.PackageSmoke
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 ShortcutChecks.cs 拆分 / Extracted from ShortcutChecks.cs
// 功能说明 / Description : 为 ShortcutChecks 提供 Snapshot 操作，调用范围由 ShortcutProbeState 限定。
//                          Provides Snapshot operations for ShortcutChecks through ShortcutProbeState.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 通过独立用例核对快捷键路由。
//                          Checks shortcut dispatch using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
#if SMOKE_CONTROLS
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Dialogs;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Shortcuts;
using Windows.System;
using Windows.UI.ViewManagement;

namespace WinUI.DFUI.PackageSmoke;

internal sealed class ShortcutProbeState
{
    /// <summary>
    /// 记录 ShortcutProbeState 场景中的 Changed，用于核对预期和实际行为。
    /// <para>Captures changed for comparing expected and observed behavior in ShortcutProbeState.</para>
    /// </summary>
    public Action? Changed;
    /// <summary>
    /// 记录 ShortcutProbeState 场景中的 Window，用于核对预期和实际行为。
    /// <para>Captures window for comparing expected and observed behavior in ShortcutProbeState.</para>
    /// </summary>
    public int Window, OptIn, Protected, TabStolen, A, B, ALoads, BLoads, TabIndex, TabCount = 3, TabClosed, Child;
    /// <summary>
    /// 供 ShortcutProbeState 在处理 Enabled 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for enabled in ShortcutProbeState. Re-evaluate after a state change.</para>
    /// </summary>
    public bool Enabled = true, ChildRemoved;
    /// <summary>
    /// 记录 ShortcutProbeState 场景中的 Modal，用于核对预期和实际行为。
    /// <para>Captures modal for comparing expected and observed behavior in ShortcutProbeState.</para>
    /// </summary>
    public string Modal = "none", Error = "";
    /// <summary>
    /// 供使用方核对当前观测结果，不能用于推断后续变化。
    /// <para>Exposes the observed state without predicting later transitions.</para>
    /// </summary>
    /// <returns>供调用方继续处理的 string 结果。 / string result for the caller of snapshot.</returns>
    public string Snapshot() => $"Window={Window};OptIn={OptIn};Protected={Protected};TabStolen={TabStolen};A={A};B={B};ALoads={ALoads};BLoads={BLoads};TabIndex={TabIndex};TabCount={TabCount};TabClosed={TabClosed};Child={Child};ChildRemoved={ChildRemoved};Enabled={Enabled};Modal={Modal};Error={Error}";
}
#endif
