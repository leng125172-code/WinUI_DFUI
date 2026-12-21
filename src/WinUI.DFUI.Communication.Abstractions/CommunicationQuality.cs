// ============================================================================
// 文件名称 / File Name   : CommunicationQuality.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-21 Codex 从 CommunicationSample.cs 拆分 / Extracted from CommunicationSample.cs
// 功能说明 / Description : 标识采样结果的可用程度，与接收时间共同决定时效。
//                          Indicates whether a reading is usable alongside its reception timestamp.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 区分连接代次，并按逻辑载荷为样本计费。
//                          Distinguishes connection generations and accounts for logical sample bytes.
// 关键约束 / Constraints : 设备时钟可能不同步，时效由接收端判定。
//                          Determine freshness at the receiver because device clocks may differ.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 标识采样结果的可用程度，与接收时间共同决定时效。
/// <para>Indicates whether a reading is usable alongside its reception timestamp.</para>
/// </summary>
public enum CommunicationQuality
{
    /// <summary>已取得有效值，仍须核对时效。 / Valid reading subject to a separate age check.</summary>
    Good,
    /// <summary>有疑问的采样结果，使用前须核实。 / A questionable reading requiring verification.</summary>
    Uncertain,
    /// <summary>本次采样不可用，允许缺值。 / Unusable reading that may have no value.</summary>
    Bad,
    /// <summary>数据已过期，不应用作当前读数。 / Expired data unsuitable as a current reading.</summary>
    Stale
}
