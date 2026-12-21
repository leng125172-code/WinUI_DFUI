// ============================================================================
// 文件名称 / File Name   : DfuiParameterValue.cs
// 项目/模块 / Module      : WinUI.DFUI.Parameters
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiParameterContract.cs 拆分 / Extracted from DfuiParameterContract.cs
// 功能说明 / Description : 为 DfuiParameterContract 提供 Number, Boolean, Text 操作，调用范围由 DfuiParameterValue 限定。
//                          Provides Number, Boolean, Text operations for DfuiParameterContract through DfuiParameterValue.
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
/// 在 ParameterContract 中隔离 DfuiParameterValue 的参数编辑、校验与提交。
/// <para>Immutable transport value; no string-to-number guessing occurs at the adapter boundary.</para>
/// </summary>
[Bindable]
public sealed class DfuiParameterValue : IEquatable<DfuiParameterValue>
{
    private DfuiParameterValue(DfuiParameterValueKind kind, decimal? number, bool? flag, string? text)
    { Kind = kind; NumericValue = number; BooleanValue = flag; TextValue = text; }
    /// <summary>
    /// 供 DfuiParameterValue 处理参数编辑、校验与提交时使用的 Kind，按 DfuiParameterValueKind 契约传递。
    /// <para>Carries kind as DfuiParameterValueKind for parameter editing, validation and submission in DfuiParameterValue.</para>
    /// </summary>
    public DfuiParameterValueKind Kind { get; }
    /// <summary>
    /// 供 DfuiParameterValue 处理参数编辑、校验与提交时使用的 NumericValue，按 decimal? 契约传递。
    /// <para>Carries numeric value as decimal? for parameter editing, validation and submission in DfuiParameterValue.</para>
    /// </summary>
    public decimal? NumericValue { get; }
    /// <summary>
    /// 供 DfuiParameterValue 处理参数编辑、校验与提交时使用的 BooleanValue，按 bool? 契约传递。
    /// <para>Carries boolean value as bool? for parameter editing, validation and submission in DfuiParameterValue.</para>
    /// </summary>
    public bool? BooleanValue { get; }
    /// <summary>
    /// 供 DfuiParameterValue 处理参数编辑、校验与提交时使用的 TextValue，按 string? 契约传递。
    /// <para>Carries text value as string? for parameter editing, validation and submission in DfuiParameterValue.</para>
    /// </summary>
    public string? TextValue { get; }
    /// <summary>
    /// 为 DfuiParameterValue 约定 Number 的调用边界，依据参数编辑、校验与提交的当前状态处理。
    /// <para>Defines the number operation for parameter editing, validation and submission within DfuiParameterValue.</para>
    /// </summary>
    /// <param name="value">传给 Number 的 decimal 输入。 / decimal input to Number.</param>
    /// <returns>供调用方继续处理的 DfuiParameterValue 结果。 / DfuiParameterValue result for the caller of number.</returns>
    public static DfuiParameterValue Number(decimal value) => new(DfuiParameterValueKind.Number, value, null, null);
    /// <summary>
    /// 为 DfuiParameterValue 约定 Boolean 的调用边界，依据参数编辑、校验与提交的当前状态处理。
    /// <para>Defines the boolean operation for parameter editing, validation and submission within DfuiParameterValue.</para>
    /// </summary>
    /// <param name="value">传给 Boolean 的 bool 输入。 / bool input to Boolean.</param>
    /// <returns>供调用方继续处理的 DfuiParameterValue 结果。 / DfuiParameterValue result for the caller of boolean.</returns>
    public static DfuiParameterValue Boolean(bool value) => new(DfuiParameterValueKind.Boolean, null, value, null);
    /// <summary>
    /// DfuiParameterValue 处理 Text 时使用 String，结果受本次调用上下文约束。
    /// <para>Uses String in the DfuiParameterValue path for text.</para>
    /// </summary>
    /// <param name="value">传给 String 的 string 输入。 / string input to String.</param>
    /// <returns>供调用方继续处理的 DfuiParameterValue 结果。 / DfuiParameterValue result for the caller of text.</returns>
    public static DfuiParameterValue Text(string value) => String(DfuiParameterValueKind.Text, value);
    /// <summary>
    /// DfuiParameterValue 处理 Choice 时使用 String，结果受本次调用上下文约束。
    /// <para>Uses String in the DfuiParameterValue path for choice.</para>
    /// </summary>
    /// <param name="value">传给 String 的 string 输入。 / string input to String.</param>
    /// <returns>供调用方继续处理的 DfuiParameterValue 结果。 / DfuiParameterValue result for the caller of choice.</returns>
    public static DfuiParameterValue Choice(string value) => String(DfuiParameterValueKind.Choice, value);
    private static DfuiParameterValue String(DfuiParameterValueKind kind, string value)
    { ArgumentNullException.ThrowIfNull(value); if (value.Length > 4096) throw new ArgumentOutOfRangeException(nameof(value)); return new(kind, null, null, value); }
    /// <summary>
    /// 为 DfuiParameterValue 约定 Equals 的调用边界，依据参数编辑、校验与提交的当前状态处理。
    /// <para>Defines the equals operation for parameter editing, validation and submission within DfuiParameterValue.</para>
    /// </summary>
    /// <param name="other">传给 Equals 的 DfuiParameterValue? 输入。 / DfuiParameterValue? input to Equals.</param>
    /// <returns>满足 Equals 判定条件时为真。 / True when the equals condition holds.</returns>
    public bool Equals(DfuiParameterValue? other) => other is not null && Kind == other.Kind && NumericValue == other.NumericValue && BooleanValue == other.BooleanValue && TextValue == other.TextValue;
    /// <inheritdoc />
    /// <remarks>
    /// 为 DfuiParameterValue 约定 Equals 的调用边界，依据参数编辑、校验与提交的当前状态处理。
    /// <para>Defines the equals operation for parameter editing, validation and submission within DfuiParameterValue.</para>
    /// </remarks>
    public override bool Equals(object? obj) => obj is DfuiParameterValue other && Equals(other);
    /// <inheritdoc />
    /// <remarks>
    /// DfuiParameterValue 处理 Get Hash Code 时使用 Combine，结果受本次调用上下文约束。
    /// <para>Uses Combine in the DfuiParameterValue path for get hash code.</para>
    /// </remarks>
    public override int GetHashCode() => HashCode.Combine(Kind, NumericValue, BooleanValue, TextValue);
    /// <inheritdoc />
    /// <remarks>
    /// 生成 DfuiParameterValue 的文本表示，不用作稳定的序列化协议。
    /// <para>Formats DfuiParameterValue for display without defining a persistence format.</para>
    /// </remarks>
    public override string ToString() => NumericValue?.ToString("0.############################", System.Globalization.CultureInfo.InvariantCulture) ?? BooleanValue?.ToString() ?? TextValue ?? "";
}
