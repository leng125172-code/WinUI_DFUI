// ============================================================================
// 文件名称 / File Name   : CommunicationWriteRequest.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
// 功能说明 / Description : 约束单次写入的目标会话、操作身份和点位载荷。
//                          Constrains a write to one session, operation identity and point payload.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在入队前复制变更集并校验点位与字节数。
//                          Snapshots the change set and checks point and byte limits before admission.
// 关键约束 / Constraints : 构造请求不执行写入，期望版本由应用核对。
//                          Construction performs no writes. The application checks the expected revision.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

using System.Collections.ObjectModel;
using System.Text;

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 限制单个请求的规模。队列总量与在途请求另由运行时限制。
/// <para>Bounds one request. The runtime separately limits queued and in-flight work.</para>
/// </summary>
public sealed class CommunicationWriteLimits
{
    /// <summary>
    /// 为单次写入设置点数和载荷上限。
    /// <para>Sets point and payload budgets for a single write.</para>
    /// </summary>
    /// <param name="maximumPoints">允许 1～4096 个点，默认 256。 / Allows 1 to 4096 points, default 256.</param>
    /// <param name="maximumPayloadBytes">允许 1～16777216 字节，默认 65536。 / Allows 1 to 16777216 bytes, default 65536.</param>
    /// <exception cref="ArgumentOutOfRangeException">任一上限超出支持范围。 / Either budget falls outside its supported range.</exception>
    public CommunicationWriteLimits(int maximumPoints = 256, int maximumPayloadBytes = 65_536)
    {
        if (maximumPoints is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(maximumPoints));
        if (maximumPayloadBytes is < 1 or > 16_777_216) throw new ArgumentOutOfRangeException(nameof(maximumPayloadBytes));
        MaximumPoints = maximumPoints;
        MaximumPayloadBytes = maximumPayloadBytes;
    }

    /// <summary>
    /// 单次变更集中不同点位的数量上限。
    /// <para>Maximum distinct points in one change set.</para>
    /// </summary>
    public int MaximumPoints { get; }
    /// <summary>
    /// 标识文本和写入值共用的字节上限。
    /// <para>Shared byte limit for identity strings and values.</para>
    /// </summary>
    public int MaximumPayloadBytes { get; }
}

/// <summary>
/// 保存指定连接的一次写入意图，创建请求时不入队也不发送。
/// <para>Captures a write intent for one connection without queuing or sending it.</para>
/// </summary>
public sealed class CommunicationWriteRequest
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <summary>
    /// 复制并验证变更集，每个点位只允许出现一次。
    /// <para>Snapshots and validates the change set, allowing one entry per point.</para>
    /// </summary>
    /// <param name="session">写入绑定的连接代次。 / Target connection generation.</param>
    /// <param name="operationId">用于识别重复提交的非空操作标识。 / Nonempty identifier used to detect repeat submissions.</param>
    /// <param name="actor">发起方标识，最长 256 个字符且首尾无空白。 / Trimmed initiator ID up to 256 characters.</param>
    /// <param name="expectedRevision">可选的非负应用版本号。 / Optional nonnegative application revision.</param>
    /// <param name="changes">至少一个点位和对应值，点位标识最长 256 个字符。 / At least one point and value, with keys up to 256 characters.</param>
    /// <param name="limits">为空时采用默认单次预算。 / Null selects the default request budgets.</param>
    /// <exception cref="ArgumentNullException">会话、发起方、集合、键或值为空引用。 / Null session, actor, collection, key or value.</exception>
    /// <exception cref="ArgumentException">标识或编码无效，变更为空、重复或超限。 / Invalid identity or encoding, empty changes, duplicate points or exceeded budgets.</exception>
    /// <exception cref="ArgumentOutOfRangeException">期望版本号为负数。 / The expected revision is negative.</exception>
    public CommunicationWriteRequest(CommunicationSessionId session, Guid operationId, string actor,
        long? expectedRevision, IEnumerable<KeyValuePair<string, CommunicationValue>> changes,
        CommunicationWriteLimits? limits = null)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (operationId == Guid.Empty) throw new ArgumentException("An operation identity is required.", nameof(operationId));
        ValidateIdentity(actor, 256, nameof(actor));
        if (expectedRevision is < 0) throw new ArgumentOutOfRangeException(nameof(expectedRevision));
        ArgumentNullException.ThrowIfNull(changes);
        limits ??= new CommunicationWriteLimits();
        // [AI-Note] 变长标识参与队列预算，固定大小的数值和 GUID 另行控制。
        // [AI-Note] Charge variable identifiers to the queue budget. Fixed numbers and GUIDs are bounded separately.
        long size = StrictByteCount(session.DeviceId) + StrictByteCount(actor);
        var copy = new Dictionary<string, CommunicationValue>(StringComparer.Ordinal);
        if (size > limits.MaximumPayloadBytes) throw new ArgumentException("Write payload budget exceeded.", nameof(changes));
        foreach (var pair in changes)
        {
            if (copy.Count == limits.MaximumPoints)
                throw new ArgumentException("Write point budget exceeded.", nameof(changes));
            ValidateIdentity(pair.Key, 256, nameof(changes));
            ArgumentNullException.ThrowIfNull(pair.Value);
            // [AI-Note] 严格校验编码，避免实际下发的文本被替换字符改变。
            // [AI-Note] Validate encoding strictly to avoid sending substituted characters to a device.
            var valueSize = pair.Value.Kind == CommunicationValueKind.Text
                ? StrictByteCount((string)pair.Value.ToObject()) : pair.Value.PayloadSizeBytes;
            size += (long)StrictByteCount(pair.Key) + valueSize;
            if (size > limits.MaximumPayloadBytes)
                throw new ArgumentException("Write payload budget exceeded.", nameof(changes));
            if (!copy.TryAdd(pair.Key, pair.Value))
                throw new ArgumentException("Duplicate write point identity.", nameof(changes));
        }
        if (copy.Count == 0) throw new ArgumentException("A write must contain at least one point.", nameof(changes));
        Session = session;
        OperationId = operationId;
        Actor = actor;
        ExpectedRevision = expectedRevision;
        Changes = new ReadOnlyDictionary<string, CommunicationValue>(copy);
        PayloadSizeBytes = checked((int)size);
    }

    /// <summary>
    /// 防止重连前的请求被应用到新连接。
    /// <para>Fences a pending write against a replacement connection.</para>
    /// </summary>
    public CommunicationSessionId Session { get; }
    /// <summary>
    /// 调用方重试时用于关联同一写入意图的标识。
    /// <para>Correlates submissions for the same write intent.</para>
    /// </summary>
    public Guid OperationId { get; }
    /// <summary>
    /// 审计中记录的发起方，不代表写权限已获批准。
    /// <para>Initiator recorded for auditing. Its presence does not authorize a write.</para>
    /// </summary>
    public string Actor { get; }
    /// <summary>
    /// 应用层前置条件，不保证设备支持原子比较并交换。
    /// <para>Application precondition without a device-level compare-and-swap guarantee.</para>
    /// </summary>
    public long? ExpectedRevision { get; }
    /// <summary>
    /// 按点位标识精确匹配的只读变更集。
    /// <para>Read-only changes matched by exact point identity.</para>
    /// </summary>
    public IReadOnlyDictionary<string, CommunicationValue> Changes { get; }
    /// <summary>
    /// 包括设备、发起方、点位标识及写入值的逻辑字节数。
    /// <para>Logical bytes of device, actor, point identities and write values.</para>
    /// </summary>
    public int PayloadSizeBytes { get; }

    private static void ValidateIdentity(string value, int maximumLength, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, name);
        if (value.Length > maximumLength || value.Trim() != value)
            throw new ArgumentException("Identity must be trimmed and within its length budget.", name);
    }

    private static int StrictByteCount(string value)
    {
        try { return StrictUtf8.GetByteCount(value); }
        catch (EncoderFallbackException error)
        { throw new ArgumentException("Write text and identities must contain valid Unicode.", error); }
    }
}
