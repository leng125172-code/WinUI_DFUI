// ============================================================================
// 文件名称 / File Name   : ParameterEditorTemplateSelector.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IndustrialParameterEditor.cs 拆分 / Extracted from IndustrialParameterEditor.cs
//                          2026-12-29 Codex 区分固定只读行与临时禁写状态 / Distinguish fixed read-only rows from temporary write restrictions
// 功能说明 / Description : 为 IndustrialParameterEditor 提供 SelectTemplateCore 操作，调用范围由 ParameterEditorTemplateSelector 限定。
//                          Provides SelectTemplateCore operations for IndustrialParameterEditor through ParameterEditorTemplateSelector.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 ParameterEditor。
//                          Map view data and interaction results to ParameterEditor.
// 关键约束 / Constraints : 将编辑草稿与已提交值分开，提交前重新核对约束。
//                          Keep drafts separate from committed values and validate before applying changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using WinUI.DFUI.Parameters;

namespace WinUI.DFUI.Controls;

internal sealed class ParameterEditorTemplateSelector : DataTemplateSelector
{
    /// <summary>
    /// 供 ParameterEditorTemplateSelector 处理参数编辑、校验与提交时使用的 TextTemplate，按 DataTemplate? 契约传递。
    /// <para>Carries text template as DataTemplate? for parameter editing, validation and submission in ParameterEditorTemplateSelector.</para>
    /// </summary>
    public DataTemplate? TextTemplate { get; set; }
    /// <summary>
    /// 定义级只读数值和文本使用单向绑定，保留原生选区与复制操作。
    /// <para>Use one-way binding for immutable numbers and text while retaining native selection and copying.</para>
    /// </summary>
    public DataTemplate? ReadOnlyTextTemplate { get; set; }
    /// <summary>
    /// 供 ParameterEditorTemplateSelector 处理参数编辑、校验与提交时使用的 BooleanTemplate，按 DataTemplate? 契约传递。
    /// <para>Carries boolean template as DataTemplate? for parameter editing, validation and submission in ParameterEditorTemplateSelector.</para>
    /// </summary>
    public DataTemplate? BooleanTemplate { get; set; }
    /// <summary>
    /// 供 ParameterEditorTemplateSelector 处理参数编辑、校验与提交时使用的 ChoiceTemplate，按 DataTemplate? 契约传递。
    /// <para>Carries choice template as DataTemplate? for parameter editing, validation and submission in ParameterEditorTemplateSelector.</para>
    /// </summary>
    public DataTemplate? ChoiceTemplate { get; set; }
    /// <inheritdoc />
    /// <remarks>
    /// 固定只读行单独显示。权限切换或待提交时，沿用原编辑器和草稿绑定。
    /// <para>Only immutable rows get a separate presentation. Keep the draft binding during permission changes and saves.</para>
    /// </remarks>
    protected override DataTemplate? SelectTemplateCore(object item)
    {
        if (item is not DfuiParameterDraft row) return null;
        if (row.UsesBoolean) return BooleanTemplate;
        if (row.UsesChoice) return ChoiceTemplate;
        return row.Definition.IsReadOnly ? ReadOnlyTextTemplate ?? TextTemplate : TextTemplate;
    }

    /// <inheritdoc />
    protected override DataTemplate? SelectTemplateCore(object item, DependencyObject container) => SelectTemplateCore(item);
}
