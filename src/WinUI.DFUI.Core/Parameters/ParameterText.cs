// ============================================================================
// 文件名称 / File Name   : ParameterText.cs
// 项目/模块 / Module      : WinUI.DFUI.Parameters
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 ParameterText 中的界面文本与格式化。
//                          Handles UI text and formatting in ParameterText.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 在 Parameters 内协调调用方和 ParameterText 的数据边界。
//                          Coordinates data exchanged with ParameterText in Parameters.
// 关键约束 / Constraints : 显示文本随区域变化，不用作持久化键。
//                          Do not persist localized labels as keys.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using WinUI.DFUI.Localization;

namespace WinUI.DFUI.Parameters;

internal static class ParameterText
{
    internal static string Get(string key) => DfuiStringCatalog.Core.Get("Parameter" + key);
    internal static string Format(string key, params object?[] values) => string.Format(CultureInfo.CurrentCulture, Get(key), values);
}
