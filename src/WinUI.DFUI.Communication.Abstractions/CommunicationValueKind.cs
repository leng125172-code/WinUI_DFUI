// ============================================================================
// 文件名称 / File Name   : CommunicationValueKind.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-21 Codex 从 CommunicationSample.cs 拆分 / Extracted from CommunicationSample.cs
// 功能说明 / Description : 限定驱动交付的数据类型及逻辑载荷计量方式。
//                          Specifies the decoded value type and how its logical payload is measured.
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
/// 限定驱动交付的数据类型及逻辑载荷计量方式。
/// <para>Specifies the decoded value type and how its logical payload is measured.</para>
/// </summary>
public enum CommunicationValueKind
{
    /// <summary>开关量，逻辑载荷为一字节。 / Discrete state charged as one byte.</summary>
    Boolean,
    /// <summary>可为负的整数读数。 / Integer readings that can be negative.</summary>
    Int64,
    /// <summary>无符号计数或寄存器值。 / Unsigned counters or register values.</summary>
    UInt64,
    /// <summary>仅接受有限的双精度值。 / Finite double precision values only.</summary>
    Float64,
    /// <summary>十进制定点读数，按 16 字节计入预算。 / Decimal readings charged at 16 bytes.</summary>
    Decimal,
    /// <summary>按严格 UTF-8 编码计量的文本。 / Text measured with strict UTF-8 encoding.</summary>
    Text,
    /// <summary>保留驱动提供的字节顺序。 / Binary data in adapter-supplied byte order.</summary>
    Bytes
}
