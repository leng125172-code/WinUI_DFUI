// ============================================================================
// 文件名称 / File Name   : DfuiWindowBounds.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiWindowPlacement.cs 拆分 / Extracted from DfuiWindowPlacement.cs
// 功能说明 / Description : 处理 WindowPlacement 中的窗口位置恢复。
//                          A window or monitor work-area rectangle in physical pixels.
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
/// <para>A window or monitor work-area rectangle in physical pixels.</para>
/// </summary>
/// <param name="X">本次调用的 X 输入，按 int 约定处理。 / int input for x in this operation.</param>
/// <param name="Y">本次调用的 Y 输入，按 int 约定处理。 / int input for y in this operation.</param>
/// <param name="Width">布局计算可用的横向空间。 / Horizontal space available to the layout calculation.</param>
/// <param name="Height">布局计算可用的纵向空间。 / Vertical space available to the layout calculation.</param>
public readonly record struct DfuiWindowBounds(int X, int Y, int Width, int Height)
{
    /// <summary>
    /// 供 DfuiWindowBounds 在处理 Is Valid 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is valid in DfuiWindowBounds. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsValid => Width > 0 && Height > 0;
}
