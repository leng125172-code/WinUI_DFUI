// ============================================================================
// 文件名称 / File Name   : DfuiParameterDraft.cs
// 项目/模块 / Module      : WinUI.DFUI.Parameters
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiParameterEditSession.cs 拆分 / Extracted from DfuiParameterEditSession.cs
//                          2026-12-29 Codex 区分固定只读行与临时禁写状态 / Distinguish fixed read-only rows from temporary write restrictions
// 功能说明 / Description : 为 DfuiParameterEditSession 提供 CheckWritable, TryGetValue 操作，调用范围由 DfuiParameterDraft 限定。
//                          Provides CheckWritable, TryGetValue operations for DfuiParameterEditSession through DfuiParameterDraft.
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
/// 在 ParameterEditSession 中隔离 DfuiParameterDraft 的参数编辑、校验与提交。
/// <para>Text is a draft editor representation; transport values remain typed and validated.</para>
/// </summary>
[XamlBindable]
public sealed class DfuiParameterDraft : ObservableObject
{
    private string _text, _choice, _error = "";
    private bool _flag, _canEdit;
    /// <summary>
    /// 为 DfuiParameterDraft 绑定本次使用的依赖与初始条件（definition, value）。
    /// <para>Initializes DfuiParameterDraft with the supplied definition, value context.</para>
    /// </summary>
    /// <param name="definition">设备或服务初始化使用的配置快照。不可为空。 / Configuration used to initialize the device or service. Required.</param>
    /// <param name="value">传给 ArgumentException 的 DfuiParameterValue 输入。不可为空。 / DfuiParameterValue input to ArgumentException. Required.</param>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>definition.Validate(value).Length != 0</c>。 / Rejected when a guard holds, including <c>definition.Validate(value).Length != 0</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public DfuiParameterDraft(DfuiParameterDefinition definition, DfuiParameterValue value)
    {
        ArgumentNullException.ThrowIfNull(definition); ArgumentNullException.ThrowIfNull(value);
        if (definition.Validate(value).Length != 0) throw new ArgumentException("Invalid initial parameter value.", nameof(value));
        Definition = definition; _text = value.ToString(); _choice = value.TextValue ?? ""; _flag = value.BooleanValue ?? false; _canEdit = !definition.IsReadOnly;
    }
    /// <summary>
    /// 供 DfuiParameterDraft 处理参数编辑、校验与提交时使用的 Definition，按 DfuiParameterDefinition 契约传递。
    /// <para>Carries definition as DfuiParameterDefinition for parameter editing, validation and submission in DfuiParameterDraft.</para>
    /// </summary>
    public DfuiParameterDefinition Definition { get; }
    /// <summary>
    /// 供 DfuiParameterDraft 呈现 Text，不作为持久化标识。
    /// <para>Presentation text for DfuiParameterDraft text. Do not use it as a persisted key.</para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>value.Length &gt; 4096</c>。 / Rejected when a guard holds, including <c>value.Length &gt; 4096</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public string Text { get => _text; set { CheckWritable(); ArgumentNullException.ThrowIfNull(value); if (value.Length > 4096) throw new ArgumentOutOfRangeException(nameof(value)); SetProperty(ref _text, value); } }
    /// <summary>
    /// 供 DfuiParameterDraft 在处理 Boolean Value 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for boolean value in DfuiParameterDraft. Re-evaluate after a state change.</para>
    /// </summary>
    public bool BooleanValue { get => _flag; set { CheckWritable(); SetProperty(ref _flag, value); } }
    /// <summary>
    /// 用于在 DfuiParameterDraft 范围内关联 Choice Key 对应的记录，不能以显示文本替代。
    /// <para>Correlates choice key records within DfuiParameterDraft independently of display text.</para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>value.Length &gt; 128</c>。 / Rejected when a guard holds, including <c>value.Length &gt; 128</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public string ChoiceKey { get => _choice; set { CheckWritable(); ArgumentNullException.ThrowIfNull(value); if (value.Length > 128) throw new ArgumentOutOfRangeException(nameof(value)); SetProperty(ref _choice, value); } }
    /// <summary>
    /// 由当前实例的 <c>_error; internal set =&gt; SetProperty(ref _error, value); }</c> 计算，读取时以 DfuiParameterDraft 的状态为准。
    /// <para>Derived from <c>_error; internal set =&gt; SetProperty(ref _error, value); }</c> in the current DfuiParameterDraft context.</para>
    /// </summary>
    public string Error { get => _error; internal set => SetProperty(ref _error, value); }
    /// <summary>
    /// 供 DfuiParameterDraft 在处理 Can Edit 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for can edit in DfuiParameterDraft. Re-evaluate after a state change.</para>
    /// </summary>
    public bool CanEdit { get => _canEdit; internal set { if (SetProperty(ref _canEdit, value)) OnPropertyChanged(nameof(IsTextReadOnly)); } }
    /// <summary>
    /// 供 DfuiParameterDraft 在处理 Is Text Read Only 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is text read only in DfuiParameterDraft. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsTextReadOnly => !CanEdit;
    /// <summary>
    /// 供 DfuiParameterDraft 呈现 Uses Text，不作为持久化标识。
    /// <para>Presentation text for DfuiParameterDraft uses text. Do not use it as a persisted key.</para>
    /// </summary>
    public bool UsesText => Definition.Kind is DfuiParameterKind.Integer or DfuiParameterKind.Decimal or DfuiParameterKind.Text;
    /// <summary>
    /// 供 DfuiParameterDraft 在处理 Uses Boolean 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for uses boolean in DfuiParameterDraft. Re-evaluate after a state change.</para>
    /// </summary>
    public bool UsesBoolean => Definition.Kind == DfuiParameterKind.Boolean;
    /// <summary>
    /// 供 DfuiParameterDraft 在处理 Uses Choice 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for uses choice in DfuiParameterDraft. Re-evaluate after a state change.</para>
    /// </summary>
    public bool UsesChoice => Definition.Kind == DfuiParameterKind.Choice;
    /// <summary>
    /// 固定只读参数显示单位和只读原因，可写参数保留输入范围和步长。
    /// <para>Fixed rows show the unit and read-only reason. Editable rows retain range and step guidance.</para>
    /// </summary>
    public string Description
    {
        get
        {
            string hint = string.Empty;
            if (Definition.IsReadOnly)
                hint = string.IsNullOrWhiteSpace(Definition.ReadOnlyReason)
                    ? ParameterText.Get("ReadOnlyField")
                    : ParameterText.Format("DescriptionReadOnly", Definition.ReadOnlyReason);
            else if (Definition.Minimum is { } minimum)
                hint = ParameterText.Format("DescriptionRange", minimum, Definition.Maximum, Definition.Step);

            if (Definition.Unit.Length == 0) return hint;
            return hint.Length == 0 ? Definition.Unit : $"{Definition.Unit} · {hint}";
        }
    }

    private void CheckWritable() { if (Definition.IsReadOnly) throw new InvalidOperationException(ParameterText.Get("ReadOnlyError")); }
    /// <summary>
    /// 尝试在 DfuiParameterDraft 中执行 Get Value，调用方须检查返回结果再推进状态。
    /// <para>Attempts to get value in DfuiParameterDraft. Check the outcome before advancing state.</para>
    /// </summary>
    /// <param name="value">传给 Validate 的 DfuiParameterValue? 输入。 / DfuiParameterValue? input to Validate.</param>
    /// <param name="error">传给 TryGetValue 的 string 输入。 / string input to TryGetValue.</param>
    /// <returns>满足 TryGetValue 判定条件时为真。 / True when the try get value condition holds.</returns>
    public bool TryGetValue(out DfuiParameterValue? value, out string error)
    {
        value = null;
        switch (Definition.Kind)
        {
            case DfuiParameterKind.Integer:
            case DfuiParameterKind.Decimal:
                if (!decimal.TryParse(Text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n)) { error = ParameterText.Get("InvalidNumber"); return false; }
                value = DfuiParameterValue.Number(n); break;
            case DfuiParameterKind.Boolean: value = DfuiParameterValue.Boolean(BooleanValue); break;
            case DfuiParameterKind.Choice: value = DfuiParameterValue.Choice(ChoiceKey); break;
            case DfuiParameterKind.Text: value = DfuiParameterValue.Text(Text); break;
        }
        error = value is null ? ParameterText.Get("UnsupportedKind") : Definition.Validate(value);
        return error.Length == 0;
    }
}
