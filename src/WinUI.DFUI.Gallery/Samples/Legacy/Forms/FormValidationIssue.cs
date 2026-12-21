// ============================================================================
// 文件名称 / File Name   : FormValidationIssue.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Forms
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DeviceFormViewModel.cs 拆分 / Extracted from DeviceFormViewModel.cs
// 功能说明 / Description : 将 FieldKey, Message 等关联数据传给 DeviceFormViewModel，保持同一份上下文。
//                          Groups FieldKey, Message in a single FormValidationIssue context for DeviceFormViewModel.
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
/// 将 DeviceFormViewModel 的相关字段作为一组传递，保留同一次调用的上下文。
/// <para>Carries related DeviceFormViewModel fields together for a single invocation.</para>
/// </summary>
/// <param name="FieldKey">本次调用的 FieldKey 输入，按 string 约定处理。 / string input for field key in this operation.</param>
/// <param name="Message">本次投递或记录的消息。 / Message to deliver or record.</param>
public sealed record FormValidationIssue(string FieldKey, string Message) {
/// <inheritdoc />
/// <remarks>
/// 生成 FormValidationIssue 的文本表示，不用作稳定的序列化协议。
/// <para>Formats FormValidationIssue for display without defining a persistence format.</para>
/// </remarks>
public override string ToString() => Message; }
