// ============================================================================
// 文件名称 / File Name   : CommunicationWriteLimits.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-21 Codex 从 CommunicationWriteRequest.cs 拆分 / Extracted from CommunicationWriteRequest.cs
// 功能说明 / Description : 限制单个请求的规模。队列总量与在途请求另由运行时限制。
//                          Bounds one request. The runtime separately limits queued and in-flight work.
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
