// ============================================================================
// 文件名称 / File Name   : DfuiParameterIssue.cs
// 项目/模块 / Module      : WinUI.DFUI.Parameters
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiParameterEditSession.cs 拆分 / Extracted from DfuiParameterEditSession.cs
// 功能说明 / Description : 为 DfuiParameterEditSession 提供 ToString 操作，调用范围由 DfuiParameterIssue 限定。
//                          Provides ToString operations for DfuiParameterEditSession through DfuiParameterIssue.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Parameters 内协调调用方和 ParameterEditSession 的数据边界。
//                          Coordinates data exchanged with ParameterEditSession in Parameters.
// 关键约束 / Constraints : 将编辑草稿与已提交值分开，提交前重新核对约束。
//                          Keep drafts separate from committed values and validate before applying changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using XamlBindable = Microsoft.UI.Xaml.Data.BindableAttribute;

namespace WinUI.DFUI.Parameters;

/// <summary>
/// 在 ParameterEditSession 中隔离 DfuiParameterIssue 的参数编辑、校验与提交。
/// <para>Isolates parameter editing, validation and submission for DfuiParameterIssue within ParameterEditSession.</para>
/// </summary>
[XamlBindable]
public sealed class DfuiParameterIssue
{
    /// <summary>
    /// 为 DfuiParameterIssue 绑定本次使用的依赖与初始条件（key, message）。
    /// <para>Initializes DfuiParameterIssue with the supplied key, message context.</para>
    /// </summary>
    /// <param name="key">传给 Text 的 string 输入。 / string input to Text.</param>
    /// <param name="message">本次投递或记录的消息。 / Message to deliver or record.</param>
    public DfuiParameterIssue(string key, string message) { Key = ParameterGuard.Text(key, 128, true); Message = ParameterGuard.Text(message, 1024); }
    /// <summary>
    /// 用于在 DfuiParameterIssue 范围内关联 Key 对应的记录，不能以显示文本替代。
    /// <para>Correlates key records within DfuiParameterIssue independently of display text.</para>
    /// </summary>
    public string Key { get; }
    /// <summary>
    /// 供 DfuiParameterIssue 呈现 Message，不作为持久化标识。
    /// <para>Presentation text for DfuiParameterIssue message. Do not use it as a persisted key.</para>
    /// </summary>
    public string Message { get; }
    /// <inheritdoc />
    /// <remarks>
    /// 生成 DfuiParameterIssue 的文本表示，不用作稳定的序列化协议。
    /// <para>Formats DfuiParameterIssue for display without defining a persistence format.</para>
    /// </remarks>
    public override string ToString() => Message;
}
