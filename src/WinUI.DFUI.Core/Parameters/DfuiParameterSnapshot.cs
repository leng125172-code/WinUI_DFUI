// ============================================================================
// 文件名称 / File Name   : DfuiParameterSnapshot.cs
// 项目/模块 / Module      : WinUI.DFUI.Parameters
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiParameterContract.cs 拆分 / Extracted from DfuiParameterContract.cs
// 功能说明 / Description : 为 DfuiParameterContract 提供 ArgumentException 操作，调用范围由 DfuiParameterSnapshot 限定。
//                          Provides ArgumentException operations for DfuiParameterContract through DfuiParameterSnapshot.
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
/// 在 ParameterContract 中隔离 DfuiParameterSnapshot 的参数编辑、校验与提交。
/// <para>Isolates parameter editing, validation and submission for DfuiParameterSnapshot within ParameterContract.</para>
/// </summary>
[Bindable]
public sealed class DfuiParameterSnapshot
{
    /// <summary>
    /// 为 DfuiParameterSnapshot 绑定本次使用的依赖与初始条件（deviceId, revision, definitions, values）。
    /// <para>Initializes DfuiParameterSnapshot with the supplied deviceId, revision, definitions, values context.</para>
    /// </summary>
    /// <param name="deviceId">用于关联配置和会话的设备标识。 / Device key linking configuration and session.</param>
    /// <param name="revision">用于初始化 Revision 的 long 值。 / long value used to initialize Revision.</param>
    /// <param name="definitions">本次处理使用的 definitions 集合，调用期间保持内容稳定。不可为空。 / Input sequence for definitions. Keep it stable during the call. Required.</param>
    /// <param name="values">本次处理使用的 values 集合，调用期间保持内容稳定。不可为空。 / Input sequence for values. Keep it stable during the call. Required.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>revision &lt; 0</c>。 / Rejected when a guard holds, including <c>revision &lt; 0</c>.</exception>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>values.Count != copy.Count</c>。 / Rejected when a guard holds, including <c>values.Count != copy.Count</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public DfuiParameterSnapshot(string deviceId, long revision, IEnumerable<DfuiParameterDefinition> definitions, IReadOnlyDictionary<string, DfuiParameterValue> values)
    {
        DeviceId = ParameterGuard.Text(deviceId, 128); if (revision < 0) throw new ArgumentOutOfRangeException(nameof(revision));
        ArgumentNullException.ThrowIfNull(definitions); ArgumentNullException.ThrowIfNull(values);
        var catalog = definitions.ToArray();
        if (catalog.Length is < 1 or > 128 || catalog.Any(d => d is null) || catalog.Select(d => d.Key).Distinct(StringComparer.Ordinal).Count() != catalog.Length)
            throw new ArgumentException("Parameter definitions must be unique and bounded.", nameof(definitions));
        var copy = new Dictionary<string, DfuiParameterValue>(StringComparer.Ordinal);
        foreach (var definition in catalog)
        {
            if (!values.TryGetValue(definition.Key, out var value) || value is null || definition.Validate(value).Length != 0)
                throw new ArgumentException("Snapshot values must match every definition.", nameof(values));
            copy.Add(definition.Key, value);
        }
        if (values.Count != copy.Count) throw new ArgumentException("Snapshot contains unknown keys.", nameof(values));
        Revision = revision; Definitions = Array.AsReadOnly(catalog); Values = new ReadOnlyDictionary<string, DfuiParameterValue>(copy);
    }
    /// <summary>
    /// 关联同一设备的配置和运行状态，显示名称变化不应改变该键。
    /// <para>Joins configuration and runtime state for one device independently of display labels.</para>
    /// </summary>
    public string DeviceId { get; }
    /// <summary>
    /// 供提交方检测并发修改，使用前应与当前版本核对。
    /// <para>Lets a submitter detect concurrent changes by comparing revisions.</para>
    /// </summary>
    public long Revision { get; }
    /// <summary>
    /// 供 DfuiParameterSnapshot 处理参数编辑、校验与提交时使用的 Definitions，按 IReadOnlyList&lt;DfuiParameterDefinition&gt; 契约传递。
    /// <para>Carries definitions as IReadOnlyList&lt;DfuiParameterDefinition&gt; for parameter editing, validation and submission in DfuiParameterSnapshot.</para>
    /// </summary>
    public IReadOnlyList<DfuiParameterDefinition> Definitions { get; }
    /// <summary>
    /// 供 DfuiParameterSnapshot 处理参数编辑、校验与提交时使用的 Values，按 IReadOnlyDictionary&lt;string, DfuiParameterValue&gt; 契约传递。
    /// <para>Carries values as IReadOnlyDictionary&lt;string, DfuiParameterValue&gt; for parameter editing, validation and submission in DfuiParameterSnapshot.</para>
    /// </summary>
    public IReadOnlyDictionary<string, DfuiParameterValue> Values { get; }
}
