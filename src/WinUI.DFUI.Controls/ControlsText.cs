// ============================================================================
// 文件名称 / File Name   : ControlsText.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 ControlsText 的界面文本与格式化。
//                          Coordinates UI text and formatting for ControlsText in Controls.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 ControlsText。
//                          Map view data and interaction results to ControlsText.
// 关键约束 / Constraints : 显示文本随区域变化，不用作持久化键。
//                          Do not persist localized labels as keys.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Localization;

namespace WinUI.DFUI.Controls;

internal static class ControlsText
{
    private static readonly DfuiStringCatalog Strings = new(typeof(ControlsText).Assembly);

    /// <summary>
    /// 为 ControlsText 约定 Get 的调用边界，依据界面文本与格式化的当前状态处理。
    /// <para>Defines the get operation for UI text and formatting within ControlsText.</para>
    /// </summary>
    /// <param name="key">传给 Get 的 string 输入。 / string input to Get.</param>
    /// <returns>供调用方继续处理的 string 结果。 / string result for the caller of get.</returns>
    public static string Get(string key) => Strings.Get(key);
}
