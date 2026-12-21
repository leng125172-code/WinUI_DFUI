// ============================================================================
// 文件名称 / File Name   : IDfuiLanguageService.cs
// 项目/模块 / Module      : WinUI.DFUI.Localization
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-15
// 修改记录 / History     : 2026-12-15 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 LanguageService 中的运行时语言选择。
//                          Handles runtime language selection in LanguageService.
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
/// <para>Discovers application languages and selects the language used by WinUI resources.</para>
/// </summary>
public interface IDfuiLanguageService
{
    /// <summary>
    /// 语言选择器可列出的资源语言集合。
    /// <para>Resource languages offered by the language selector.</para>
    /// </summary>
    IReadOnlyList<DfuiLanguage> AvailableLanguages { get; }
    /// <summary>
    /// 当前界面选用的语言，缺失的资源仍按回退规则解析。
    /// <para>Selected UI language. Missing resources still follow fallback rules.</para>
    /// </summary>
    string CurrentLanguage { get; }
    /// <summary>
    /// 在 IDfuiLanguageService 的 Language Changed 事件发生时通知订阅方，使用方退出时应解除订阅。
    /// <para>Notifies IDfuiLanguageService subscribers of Language Changed. Detach handlers when their owner exits.</para>
    /// </summary>
    event EventHandler<string>? LanguageChanged;
    /// <summary>
    /// 为 IDfuiLanguageService 约定 Set Language 的调用边界，依据运行时语言选择的当前状态处理。
    /// <para>Defines the set language operation for runtime language selection within IDfuiLanguageService.</para>
    /// </summary>
    /// <param name="tag">传给 SetLanguage 的 string 输入。 / string input to SetLanguage.</param>
    void SetLanguage(string tag);
}
