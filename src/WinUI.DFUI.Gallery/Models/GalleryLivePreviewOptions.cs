// ============================================================================
// 文件名称 / File Name   : GalleryLivePreviewOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Models
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-07
// 修改记录 / History     : 2026-12-07 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 GalleryLivePreviewCode.cs 拆分 / Extracted from GalleryLivePreviewCode.cs
// 功能说明 / Description : 将 Label, TextValue, Unit, Status 等关联数据传给 GalleryLivePreviewCode，保持同一份上下文。
//                          Groups Label, TextValue, Unit, Status in a single GalleryLivePreviewOptions context for GalleryLivePreviewCode.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-07
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GalleryLivePreviewCode。
//                          Map view data and interaction results to GalleryLivePreviewCode.
// 关键约束 / Constraints : 格式调整不能改动示例代码的实际含义。
//                          Preserve the semantics of displayed code during formatting.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using System.Security;

namespace WinUI.DFUI.Gallery.Models;

/// <summary>
/// 在 Models 中组织 GalleryLivePreviewCode 的代码展示与格式处理。
/// <para>Coordinates source presentation for GalleryLivePreviewCode in Models.</para>
/// </summary>
/// <param name="Label">本次调用的 Label 输入，按 string 约定处理。省略时为 <c>"LINE-A"</c>。 / string input for label in this operation. Defaults to <c>"LINE-A"</c>.</param>
/// <param name="TextValue">本次调用的 TextValue 输入，按 string 约定处理。省略时为 <c>"35"</c>。 / string input for text value in this operation. Defaults to <c>"35"</c>.</param>
/// <param name="Unit">本次调用的 Unit 输入，按 string 约定处理。省略时为 <c>"MPa"</c>。 / string input for unit in this operation. Defaults to <c>"MPa"</c>.</param>
/// <param name="Status">本次调用的 Status 输入，按 string 约定处理。省略时为 <c>"Ready"</c>。 / string input for status in this operation. Defaults to <c>"Ready"</c>.</param>
/// <param name="ShowAccent">本次调用的 ShowAccent 输入，按 bool 约定处理。省略时为 <c>true</c>。 / bool input for show accent in this operation. Defaults to <c>true</c>.</param>
/// <param name="Progress">本次调用的 Progress 输入，按 double 约定处理。省略时为 <c>65</c>。 / double input for progress in this operation. Defaults to <c>65</c>.</param>
/// <param name="Severity">本次调用的 Severity 输入，按 string 约定处理。省略时为 <c>"Informational"</c>。 / string input for severity in this operation. Defaults to <c>"Informational"</c>.</param>
/// <param name="IsIndeterminate">本次调用的 IsIndeterminate 输入，按 bool 约定处理。省略时为 <c>false</c>。 / bool input for is indeterminate in this operation. Defaults to <c>false</c>.</param>
/// <param name="IsOpen">本次调用的 IsOpen 输入，按 bool 约定处理。省略时为 <c>true</c>。 / bool input for is open in this operation. Defaults to <c>true</c>.</param>
/// <param name="GaugeMode">本次调用的 GaugeMode 输入，按 string 约定处理。省略时为 <c>"Radial"</c>。 / string input for gauge mode in this operation. Defaults to <c>"Radial"</c>.</param>
/// <param name="GaugeValue">本次调用的 GaugeValue 输入，按 double 约定处理。省略时为 <c>35</c>。 / double input for gauge value in this operation. Defaults to <c>35</c>.</param>
public sealed record GalleryLivePreviewOptions(
    string Label = "LINE-A", string TextValue = "35", string Unit = "MPa",
    string Status = "Ready", bool ShowAccent = true, double Progress = 65,
    string Severity = "Informational", bool IsIndeterminate = false, bool IsOpen = true,
    string GaugeMode = "Radial", double GaugeValue = 35);
