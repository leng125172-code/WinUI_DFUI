// ============================================================================
// 文件名称 / File Name   : ControlLabExample.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.ControlLab
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 ControlLabCatalog.cs 拆分 / Extracted from ControlLabCatalog.cs
// 功能说明 / Description : 为 ControlLabCatalog 提供 Supports 操作，调用范围由 ControlLabExample 限定。
//                          Provides Supports operations for ControlLabCatalog through ControlLabExample.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 ControlLabCatalog。
//                          Map view data and interaction results to ControlLabCatalog.
// 关键约束 / Constraints : 诊断信息不得包含凭据或未脱敏的设备数据。
//                          Keep credentials and unredacted device data out of diagnostics.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;

namespace WinUI.DFUI.Gallery.Samples.ControlLab;

/// <summary>
/// 在 ControlLabCatalog 中隔离 ControlLabExample 的日志记录与显示。
/// <para>Gallery-owned examples. Child template parts are documented with their owning control.</para>
/// </summary>
public sealed class ControlLabExample
{
    internal ControlLabExample(string id, string category, string titleKey, string route,
        string primaryType, string[] types, string[] states, string attributes = "")
    {
        Id = id; Category = category; TitleKey = titleKey; Route = route; PrimaryType = primaryType;
        ControlTypes = Array.AsReadOnly(types);
        States = Array.AsReadOnly(states);
        Xaml = $"<c:{primaryType} xmlns:c=\"using:WinUI.DFUI.Controls\" x:Name=\"Sample\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"{attributes} />";
        CSharp = $"// Register services before building the host.\nbuilder.Services.AddDfuiControls();\n\n// Place the control in a window managed by DfuiHostLifecycle.\nvar sample = new WinUI.DFUI.Controls.{primaryType}();";
    }
    /// <summary>
    /// 在所属集合内关联记录的标识，避免用界面文本匹配。
    /// <para>Identity for correlating records within the owning collection.</para>
    /// </summary>
    public string Id { get; }
    /// <summary>
    /// 供 ControlLabExample 处理日志记录与显示时使用的 Category，按 string 契约传递。
    /// <para>Carries category as string for log capture and display in ControlLabExample.</para>
    /// </summary>
    public string Category { get; }
    /// <summary>
    /// 用于在 ControlLabExample 范围内关联 Title Key 对应的记录，不能以显示文本替代。
    /// <para>Correlates title key records within ControlLabExample independently of display text.</para>
    /// </summary>
    public string TitleKey { get; }
    /// <summary>
    /// 供 ControlLabExample 处理日志记录与显示时使用的 Route，按 string 契约传递。
    /// <para>Carries route as string for log capture and display in ControlLabExample.</para>
    /// </summary>
    public string Route { get; }
    /// <summary>
    /// 供 ControlLabExample 处理日志记录与显示时使用的 PrimaryType，按 string 契约传递。
    /// <para>Carries primary type as string for log capture and display in ControlLabExample.</para>
    /// </summary>
    public string PrimaryType { get; }
    /// <summary>
    /// 供 ControlLabExample 处理日志记录与显示时使用的 ControlTypes，按 ReadOnlyCollection&lt;string&gt; 契约传递。
    /// <para>Carries control types as ReadOnlyCollection&lt;string&gt; for log capture and display in ControlLabExample.</para>
    /// </summary>
    public ReadOnlyCollection<string> ControlTypes { get; }
    /// <summary>
    /// 供 ControlLabExample 处理日志记录与显示时使用的 States，按 ReadOnlyCollection&lt;string&gt; 契约传递。
    /// <para>Carries states as ReadOnlyCollection&lt;string&gt; for log capture and display in ControlLabExample.</para>
    /// </summary>
    public ReadOnlyCollection<string> States { get; }
    /// <summary>
    /// 供 ControlLabExample 处理日志记录与显示时使用的 Xaml，按 string 契约传递。
    /// <para>Carries xaml as string for log capture and display in ControlLabExample.</para>
    /// </summary>
    public string Xaml { get; }
    /// <summary>
    /// 供 ControlLabExample 处理日志记录与显示时使用的 CSharp，按 string 契约传递。
    /// <para>Carries csharp as string for log capture and display in ControlLabExample.</para>
    /// </summary>
    public string CSharp { get; }
    /// <summary>
    /// ControlLabExample 处理 Supports 时使用 Contains，结果受本次调用上下文约束。
    /// <para>Uses Contains in the ControlLabExample path for supports.</para>
    /// </summary>
    /// <param name="state">传给 Contains 的 string 输入。 / string input to Contains.</param>
    /// <returns>满足 Supports 判定条件时为真。 / True when the supports condition holds.</returns>
    public bool Supports(string state) => States.Contains(state, StringComparer.Ordinal);
}
