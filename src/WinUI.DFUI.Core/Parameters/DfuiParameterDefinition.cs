// ============================================================================
// 文件名称 / File Name   : DfuiParameterDefinition.cs
// 项目/模块 / Module      : WinUI.DFUI.Parameters
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiParameterContract.cs 拆分 / Extracted from DfuiParameterContract.cs
// 功能说明 / Description : 为 DfuiParameterContract 提供 ArgumentException, Validate, Mod 操作，调用范围由 DfuiParameterDefinition 限定。
//                          Provides ArgumentException, Validate, Mod operations for DfuiParameterContract through DfuiParameterDefinition.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Parameters 内协调调用方和 ParameterContract 的数据边界。
//                          Coordinates data exchanged with ParameterContract in Parameters.
// 关键约束 / Constraints : 将编辑草稿与已提交值分开，提交前重新核对约束。
//                          Keep drafts separate from committed values and validate before applying changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using Microsoft.UI.Xaml.Data;

namespace WinUI.DFUI.Parameters;

/// <summary>
/// 在 ParameterContract 中隔离 DfuiParameterDefinition 的参数编辑、校验与提交。
/// <para>Isolates parameter editing, validation and submission for DfuiParameterDefinition within ParameterContract.</para>
/// </summary>
[Bindable]
public sealed class DfuiParameterDefinition
{
    /// <summary>
    /// 为 DfuiParameterDefinition 绑定本次使用的依赖与初始条件（key, label, kind, unit）。
    /// <para>Initializes DfuiParameterDefinition with the supplied key, label, kind, unit context.</para>
    /// </summary>
    /// <param name="key">传给 Text 的 string 输入。 / string input to Text.</param>
    /// <param name="label">传给 Text 的 string 输入。 / string input to Text.</param>
    /// <param name="kind">用于初始化 Kind 的 DfuiParameterKind 值。 / DfuiParameterKind value used to initialize Kind.</param>
    /// <param name="unit">传给 Text 的 string 输入。省略时为 <c>""</c>。 / string input to Text. Defaults to <c>""</c>.</param>
    /// <param name="minimum">用于初始化 Minimum 的 decimal? 值。省略时为 <c>null</c>。 / decimal? value used to initialize Minimum. Defaults to <c>null</c>.</param>
    /// <param name="maximum">用于初始化 Maximum 的 decimal? 值。省略时为 <c>null</c>。 / decimal? value used to initialize Maximum. Defaults to <c>null</c>.</param>
    /// <param name="step">用于初始化 Step 的 decimal? 值。省略时为 <c>null</c>。 / decimal? value used to initialize Step. Defaults to <c>null</c>.</param>
    /// <param name="options">控制本次行为的配置选项。省略时为 <c>null</c>。 / Options governing this operation. Defaults to <c>null</c>.</param>
    /// <param name="isReadOnly">用于初始化 IsReadOnly 的 bool 值。省略时为 <c>false</c>。 / bool value used to initialize IsReadOnly. Defaults to <c>false</c>.</param>
    /// <param name="readOnlyReason">传给 Text 的 string 输入。省略时为 <c>""</c>。 / string input to Text. Defaults to <c>""</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!Enum.IsDefined(kind)</c>。 / Rejected when a guard holds, including <c>!Enum.IsDefined(kind)</c>.</exception>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>minimum is null || maximum is null || step is null || minimum &gt; maximum || step &lt;= 0 || choices.Length != 0</c>。 / Rejected when a guard holds, including <c>minimum is null || maximum is null || step is null || minimum &gt; maximum || step &lt;= 0 || choices.Length != 0</c>.</exception>
    public DfuiParameterDefinition(string key, string label, DfuiParameterKind kind, string unit = "", decimal? minimum = null,
        decimal? maximum = null, decimal? step = null, IEnumerable<DfuiParameterOption>? options = null, bool isReadOnly = false, string readOnlyReason = "")
    {
        Key = ParameterGuard.Text(key, 128); Label = ParameterGuard.Text(label, 128);
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        Unit = ParameterGuard.Text(unit, 32, true); ReadOnlyReason = ParameterGuard.Text(readOnlyReason, 256, true);
        var choices = options?.ToArray() ?? [];
        if (choices.Length > 128 || choices.Any(x => x is null) || choices.Select(x => x.Key).Distinct(StringComparer.Ordinal).Count() != choices.Length)
            throw new ArgumentException("Parameter choices must be unique and bounded.", nameof(options));
        if (kind is DfuiParameterKind.Integer or DfuiParameterKind.Decimal)
        {
            if (minimum is null || maximum is null || step is null || minimum > maximum || step <= 0 || choices.Length != 0)
                throw new ArgumentException("Numeric parameters require ordered bounds and a positive step.");
            if (kind == DfuiParameterKind.Integer && new[] { minimum.Value, maximum.Value, step.Value }.Any(x => decimal.Truncate(x) != x))
                throw new ArgumentException("Integer bounds and steps must be integral.");
        }
        else if (minimum is not null || maximum is not null || step is not null || (kind == DfuiParameterKind.Choice ? choices.Length == 0 : choices.Length != 0))
            throw new ArgumentException("Bounds and choices must match the parameter kind.");
        Kind = kind; Minimum = minimum; Maximum = maximum; Step = step; IsReadOnly = isReadOnly;
        Options = Array.AsReadOnly(choices);
    }
    /// <summary>
    /// 用于在 DfuiParameterDefinition 范围内关联 Key 对应的记录，不能以显示文本替代。
    /// <para>Correlates key records within DfuiParameterDefinition independently of display text.</para>
    /// </summary>
    public string Key { get; }
    /// <summary>
    /// 供 DfuiParameterDefinition 呈现 Label，不作为持久化标识。
    /// <para>Presentation text for DfuiParameterDefinition label. Do not use it as a persisted key.</para>
    /// </summary>
    public string Label { get; }
    /// <summary>
    /// 供 DfuiParameterDefinition 处理参数编辑、校验与提交时使用的 Kind，按 DfuiParameterKind 契约传递。
    /// <para>Carries kind as DfuiParameterKind for parameter editing, validation and submission in DfuiParameterDefinition.</para>
    /// </summary>
    public DfuiParameterKind Kind { get; }
    /// <summary>
    /// 与显示数值对应的计量单位，换算时应同步更新。
    /// <para>Measurement unit associated with the displayed value.</para>
    /// </summary>
    public string Unit { get; }
    /// <summary>
    /// 允许区间的下界，需与上界一起核对。
    /// <para>Lower limit to evaluate alongside the maximum.</para>
    /// </summary>
    public decimal? Minimum { get; }
    /// <summary>
    /// 允许区间的上界，需与下界一起核对。
    /// <para>Upper limit to evaluate alongside the minimum.</para>
    /// </summary>
    public decimal? Maximum { get; }
    /// <summary>
    /// 供 DfuiParameterDefinition 处理参数编辑、校验与提交时使用的 Step，按 decimal? 契约传递。
    /// <para>Carries step as decimal? for parameter editing, validation and submission in DfuiParameterDefinition.</para>
    /// </summary>
    public decimal? Step { get; }
    /// <summary>
    /// 供 DfuiParameterDefinition 在处理 Is Read Only 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is read only in DfuiParameterDefinition. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsReadOnly { get; }
    /// <summary>
    /// 供 DfuiParameterDefinition 处理参数编辑、校验与提交时使用的 ReadOnlyReason，按 string 契约传递。
    /// <para>Carries read only reason as string for parameter editing, validation and submission in DfuiParameterDefinition.</para>
    /// </summary>
    public string ReadOnlyReason { get; }
    /// <summary>
    /// 供 DfuiParameterDefinition 处理参数编辑、校验与提交时使用的 Options，按 IReadOnlyList&lt;DfuiParameterOption&gt; 契约传递。
    /// <para>Carries options as IReadOnlyList&lt;DfuiParameterOption&gt; for parameter editing, validation and submission in DfuiParameterDefinition.</para>
    /// </summary>
    public IReadOnlyList<DfuiParameterOption> Options { get; }
    /// <summary>
    /// DfuiParameterDefinition 处理 Validate 时使用 Get，结果受本次调用上下文约束。
    /// <para>Returns an empty string for a valid value. Write authorization/read-only checks remain separate.</para>
    /// </summary>
    /// <param name="value">传给 Any 的 DfuiParameterValue 输入。不可为空。 / DfuiParameterValue input to Any. Required.</param>
    /// <returns>供调用方继续处理的 string 结果。 / string result for the caller of validate.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public string Validate(DfuiParameterValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (Kind is DfuiParameterKind.Integer or DfuiParameterKind.Decimal)
        {
            if (value.Kind != DfuiParameterValueKind.Number || value.NumericValue is not { } n) return ParameterText.Get("NumberRequired");
            if (n < Minimum || n > Maximum) return ParameterText.Format("RangeRequired", Minimum, Maximum, Unit);
            if (Kind == DfuiParameterKind.Integer && decimal.Truncate(n) != n) return ParameterText.Get("IntegerRequired");
            static decimal Mod(decimal n, decimal step) { decimal r = n % step; return r < 0 ? r + step : r; }
            if (Mod(n, Step!.Value) != Mod(Minimum!.Value, Step.Value)) return ParameterText.Format("StepRequired", Step);
            return "";
        }
        return Kind switch
        {
            DfuiParameterKind.Boolean when value.Kind == DfuiParameterValueKind.Boolean => "",
            DfuiParameterKind.Text when value.Kind == DfuiParameterValueKind.Text => "",
            DfuiParameterKind.Choice when value.Kind == DfuiParameterValueKind.Choice && Options.Any(x => x.Key == value.TextValue) => "",
            _ => ParameterText.Get("InvalidValue")
        };
    }
}
