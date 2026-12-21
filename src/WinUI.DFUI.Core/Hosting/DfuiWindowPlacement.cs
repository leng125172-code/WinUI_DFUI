// ============================================================================
// 文件名称 / File Name   : DfuiWindowPlacement.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 WindowPlacement 中的窗口位置恢复。
//                          Handles window placement restoration in WindowPlacement.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 WindowPlacement 的数据边界。
//                          Coordinates data exchanged with WindowPlacement in Hosting.
// 关键约束 / Constraints : 恢复窗口时应考虑显示器变化和可用工作区。
//                          Account for monitor changes and available work area during restoration.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Hosting;

/// <summary>
/// 处理 WindowPlacement 中的窗口位置恢复。
/// <para>Normal restore bounds remain available when a window is maximized.</para>
/// </summary>
/// <param name="NormalBounds">窗口处于普通状态时的还原矩形，不能用最大化后的尺寸覆盖。 / Restore bounds preserved independently of maximized dimensions.</param>
/// <param name="IsMaximized">决定恢复窗口后是否进入最大化状态。 / Whether restoration should return the window to maximized mode.</param>
public sealed record DfuiWindowPlacement(DfuiWindowBounds NormalBounds, bool IsMaximized);
