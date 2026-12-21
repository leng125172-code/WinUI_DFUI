// ============================================================================
// 文件名称 / File Name   : CommunicationCommandCapacityOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationCommandCapacity.cs 拆分 / Extracted from CommunicationCommandCapacity.cs
// 功能说明 / Description : 限制所有未释放命令占用的总条数和总载荷字节数。
//                          Limits the combined count and payload bytes of outstanding commands.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 按租约归还容量，并分开统计条数和字节不足导致的拒绝。
//                          Release capacity through leases and count slot and byte refusals independently.
// 关键约束 / Constraints : 提交成功不代表设备已执行，发送后须保留结果证据。
//                          Submission does not establish device execution. Preserve the observed outcome.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Communication;

/// <summary>
/// 限制所有未释放命令占用的总条数和总载荷字节数。
/// <para>Limits the combined count and payload bytes of outstanding commands.</para>
/// </summary>
public sealed class CommunicationCommandCapacityOptions
{
    /// <summary>
    /// 限制所有未释放命令占用的总条数和总载荷字节数。
    /// <para>Limits the combined count and payload bytes of outstanding commands.</para>
    /// </summary>
    /// <param name="maximumOutstanding">未释放的命令条数上限，范围为 1 至 65,536。省略时为 <c>1024</c>。 / Limit of 1 through 65,536 outstanding commands. Defaults to <c>1024</c>.</param>
    /// <param name="maximumOutstandingBytes">所有在途载荷共用的字节上限，范围为 1 至 1,073,741,824。省略时为 <c>16_777_216</c>。 / Shared payload limit of 1 through 1,073,741,824 bytes. Defaults to <c>16_777_216</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>maximumOutstanding is &lt; 1 or &gt; 65_536</c>, <c>maximumOutstandingBytes is &lt; 1 or &gt; 1_073_741_824</c>。 / Rejected when a guard holds, including <c>maximumOutstanding is &lt; 1 or &gt; 65_536</c>, <c>maximumOutstandingBytes is &lt; 1 or &gt; 1_073_741_824</c>.</exception>
    public CommunicationCommandCapacityOptions(int maximumOutstanding = 1024, long maximumOutstandingBytes = 16_777_216)
    {
        if (maximumOutstanding is < 1 or > 65_536) throw new ArgumentOutOfRangeException(nameof(maximumOutstanding));
        if (maximumOutstandingBytes is < 1 or > 1_073_741_824) throw new ArgumentOutOfRangeException(nameof(maximumOutstandingBytes));
        MaximumOutstanding = maximumOutstanding; MaximumOutstandingBytes = maximumOutstandingBytes;
    }
    /// <summary>
    /// 未释放的命令条数上限，范围为 1 至 65,536。
    /// <para>Limit of 1 through 65,536 outstanding commands.</para>
    /// </summary>
    public int MaximumOutstanding { get; }
    /// <summary>
    /// 所有在途载荷共用的字节上限，范围为 1 至 1,073,741,824。
    /// <para>Shared payload limit of 1 through 1,073,741,824 bytes.</para>
    /// </summary>
    public long MaximumOutstandingBytes { get; }
}
