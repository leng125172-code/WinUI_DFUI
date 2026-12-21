// ============================================================================
// 文件名称 / File Name   : DfuiCommunicationParameterReadback.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.DfuiBridge
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-10
// 修改记录 / History     : 2026-12-10 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiCommunicationParameterContracts.cs 拆分 / Extracted from DfuiCommunicationParameterContracts.cs
// 功能说明 / Description : 为 DfuiCommunicationParameterContracts 提供 ArgumentException 操作，调用范围由 DfuiCommunicationParameterReadback 限定。
//                          Provides ArgumentException operations for DfuiCommunicationParameterContracts through DfuiCommunicationParameterReadback.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-10
// 核心职责 / Core Duty   : 在 DfuiBridge 内协调调用方和 CommunicationParameterContracts 的数据边界。
//                          Coordinates data exchanged with CommunicationParameterContracts in DfuiBridge.
// 关键约束 / Constraints : 将编辑草稿与已提交值分开，提交前重新核对约束。
//                          Keep drafts separate from committed values and validate before applying changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using WinUI.DFUI.Communication.Abstractions;
using WinUI.DFUI.Parameters;

namespace WinUI.DFUI.Communication.DfuiBridge;

/// <summary>
/// 在 CommunicationParameterContracts 中隔离 DfuiCommunicationParameterReadback 的参数编辑、校验与提交。
/// <para>One authoritative device revision and its complete parameter samples. Construction performs no IO. The source is responsible for ensuring the revision and samples belong to the same fenced read.</para>
/// </summary>
public sealed class DfuiCommunicationParameterReadback
{
    /// <summary>
    /// 为 DfuiCommunicationParameterReadback 绑定本次使用的依赖与初始条件（session, revision, bindings, samples）。
    /// <para>Initializes DfuiCommunicationParameterReadback with the supplied session, revision, bindings, samples context.</para>
    /// </summary>
    /// <param name="session">限定本次操作所属的连接或会话。不可为空。 / Session or connection owning the operation. Required.</param>
    /// <param name="revision">用于初始化 Revision 的 long 值。 / long value used to initialize Revision.</param>
    /// <param name="bindings">本次处理使用的 bindings 集合，调用期间保持内容稳定。不可为空。 / Input sequence for bindings. Keep it stable during the call. Required.</param>
    /// <param name="samples">本次处理使用的 samples 集合，调用期间保持内容稳定。不可为空。 / Input sequence for samples. Keep it stable during the call. Required.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>revision &lt; 0</c>。 / Rejected when a guard holds, including <c>revision &lt; 0</c>.</exception>
    /// <exception cref="ArgumentException">不满足调用要求，触发条件包括 <c>bindingCopy.Count == 128</c>, <c>bindingCopy.Count == 0</c>, <c>sample.Session != session || !points.Contains(sample.PointId) || !sampleCopy.TryAdd(sample.PointId, sample)</c>, <c>sampleCopy.Count != bindingCopy.Count</c>。 / Rejected when a guard holds, including <c>bindingCopy.Count == 128</c>, <c>bindingCopy.Count == 0</c>, <c>sample.Session != session || !points.Contains(sample.PointId) || !sampleCopy.TryAdd(sample.PointId, sample)</c>, <c>sampleCopy.Count != bindingCopy.Count</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public DfuiCommunicationParameterReadback(CommunicationSessionId session, long revision,
        IEnumerable<DfuiCommunicationParameterBinding> bindings, IEnumerable<CommunicationSample> samples)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (revision < 0) throw new ArgumentOutOfRangeException(nameof(revision));
        ArgumentNullException.ThrowIfNull(bindings);
        ArgumentNullException.ThrowIfNull(samples);
        var bindingCopy = new Dictionary<string, DfuiCommunicationParameterBinding>(StringComparer.Ordinal);
        var points = new HashSet<string>(StringComparer.Ordinal);
        foreach (var binding in bindings)
        {
            ArgumentNullException.ThrowIfNull(binding);
            if (bindingCopy.Count == 128) throw new ArgumentException("Parameter binding budget exceeded.", nameof(bindings));
            if (!bindingCopy.TryAdd(binding.Definition.Key, binding) || !points.Add(binding.PointId))
                throw new ArgumentException("Parameter and point identities must be unique.", nameof(bindings));
        }
        if (bindingCopy.Count == 0) throw new ArgumentException("At least one parameter binding is required.", nameof(bindings));
        var sampleCopy = new Dictionary<string, CommunicationSample>(StringComparer.Ordinal);
        foreach (var sample in samples)
        {
            ArgumentNullException.ThrowIfNull(sample);
            if (sample.Session != session || !points.Contains(sample.PointId) || !sampleCopy.TryAdd(sample.PointId, sample))
                throw new ArgumentException("Readback samples must be unique and belong to the fenced session and catalog.", nameof(samples));
        }
        if (sampleCopy.Count != bindingCopy.Count) throw new ArgumentException("Readback must contain every bound point.", nameof(samples));
        Session = session;
        Revision = revision;
        Bindings = new ReadOnlyDictionary<string, DfuiCommunicationParameterBinding>(bindingCopy);
        Samples = new ReadOnlyDictionary<string, CommunicationSample>(sampleCopy);
    }

    /// <summary>
    /// 限定事件和操作所属的连接代次，重连后需重新匹配。
    /// <para>Connection generation used to correlate events and operations across reconnects.</para>
    /// </summary>
    public CommunicationSessionId Session { get; }
    /// <summary>
    /// 供提交方检测并发修改，使用前应与当前版本核对。
    /// <para>Lets a submitter detect concurrent changes by comparing revisions.</para>
    /// </summary>
    public long Revision { get; }
    /// <summary>
    /// 供 DfuiCommunicationParameterReadback 处理参数编辑、校验与提交时使用的 Bindings，按 IReadOnlyDictionary&lt;string, DfuiCommunicationParameterBinding&gt; 契约传递。
    /// <para>Carries bindings as IReadOnlyDictionary&lt;string, DfuiCommunicationParameterBinding&gt; for parameter editing, validation and submission in DfuiCommunicationParameterReadback.</para>
    /// </summary>
    public IReadOnlyDictionary<string, DfuiCommunicationParameterBinding> Bindings { get; }
    /// <summary>
    /// 供 DfuiCommunicationParameterReadback 处理参数编辑、校验与提交时使用的 Samples，按 IReadOnlyDictionary&lt;string, CommunicationSample&gt; 契约传递。
    /// <para>Carries samples as IReadOnlyDictionary&lt;string, CommunicationSample&gt; for parameter editing, validation and submission in DfuiCommunicationParameterReadback.</para>
    /// </summary>
    public IReadOnlyDictionary<string, CommunicationSample> Samples { get; }
}
