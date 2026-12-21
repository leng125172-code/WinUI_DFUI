// ============================================================================
// 文件名称 / File Name   : DfuiLanguage.cs
// 项目/模块 / Module      : WinUI.DFUI.Localization
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-15
// 修改记录 / History     : 2026-12-15 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiLanguageService.cs 拆分 / Extracted from IDfuiLanguageService.cs
// 功能说明 / Description : 处理 LanguageService 中的运行时语言选择。
//                          A language for which the application has an embedded RESW catalog.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-15
// 核心职责 / Core Duty   : 在 Localization 内协调调用方和 LanguageService 的数据边界。
//                          Coordinates data exchanged with LanguageService in Localization.
// 关键约束 / Constraints : 语言切换仅刷新显示文本，保留资源键和设备标识。
//                          Refresh display text without changing resource keys or device identifiers.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using System.Reflection;
using Microsoft.Windows.Globalization;

namespace WinUI.DFUI.Localization;

/// <summary>
/// 处理 LanguageService 中的运行时语言选择。
/// <para>A language for which the application has an embedded RESW catalog.</para>
/// </summary>
/// <param name="tag">本次调用的 tag 输入，按 string 约定处理。 / string input for tag in this operation.</param>
/// <param name="nativeName">本次调用的 nativeName 输入，按 string 约定处理。 / string input for native name in this operation.</param>
public sealed class DfuiLanguage(string tag, string nativeName)
{
    /// <summary>
    /// 供 DfuiLanguage 处理运行时语言选择时使用的 Tag，按 string 契约传递。
    /// <para>Carries tag as string for runtime language selection in DfuiLanguage.</para>
    /// </summary>
    public string Tag { get; } = tag;
    /// <summary>
    /// 供 DfuiLanguage 呈现 Native Name，不作为持久化标识。
    /// <para>Presentation text for DfuiLanguage native name. Do not use it as a persisted key.</para>
    /// </summary>
    public string NativeName { get; } = nativeName;
}
