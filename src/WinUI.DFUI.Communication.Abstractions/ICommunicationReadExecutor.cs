// ============================================================================
// 文件名称 / File Name   : ICommunicationReadExecutor.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-21 Codex 从 CommunicationReadPlan.cs 拆分 / Extracted from CommunicationReadPlan.cs
// 功能说明 / Description : 由会话持有的可选采集接口。驱动负责报文分组与解码，不得启动脱离会话的任务或回调。
//                          Optional polling executor owned by a session. Drivers group and decode frames without detached tasks or callbacks.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 校验点表、值类型与载荷预算，将报文分组和解码留给驱动。
//                          Validates point identities, value kinds and budgets while leaving framing and decoding to drivers.
// 关键约束 / Constraints : 地址仅供驱动使用，读取失败也须保留该点位的质量信息。
//                          Keep addresses within the driver and preserve quality information even for failed reads.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

using System.Text;

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 由会话持有的可选采集接口。驱动负责报文分组与解码，不得启动脱离会话的任务或回调。
/// <para>Optional polling executor owned by a session. Drivers group and decode frames without detached tasks or callbacks.</para>
/// </summary>
public interface ICommunicationReadExecutor
{
    /// <summary>
    /// 每个配置点返回一个样本，失败点返回坏质量和空值。分配结果前必须校验数量、类型和字节限制。
    /// <para>Returns one sample per point, using bad quality and null for failures. Check count, type and byte budgets before allocation.</para>
    /// </summary>
    /// <param name="session">所有返回样本必须归属的连接。 / Connection to which all returned samples must belong.</param>
    /// <param name="plan">本轮点表与批次预算。 / Point map and budgets for this acquisition.</param>
    /// <param name="cancellationToken">请求取消采集，不能代替底层停止确认。 / Requests cancellation without certifying transport shutdown.</param>
    /// <returns>仅在原始读操作结束后完成的批次任务。 / A batch task that completes only once the original I/O has ended.</returns>
    Task<CommunicationSampleBatch> ReadAsync(CommunicationSessionId session, CommunicationReadPlan plan, CancellationToken cancellationToken);
}
