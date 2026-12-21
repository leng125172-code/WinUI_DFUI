// ============================================================================
// 文件名称 / File Name   : ControlledSessionFactory.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.TestKit
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 ControlledSessionLifetime.cs 拆分 / Extracted from ControlledSessionLifetime.cs
// 功能说明 / Description : 将设备配置映射到 Controlled 会话，连接由宿主启动。
//                          Builds the Controlled session for the host to open.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 TestKit 内协调调用方和 ControlledSessionLifetime 的数据边界。
//                          Coordinates data exchanged with ControlledSessionLifetime in TestKit.
// 关键约束 / Constraints : 更新显示时保留行列位置和对应状态。
//                          Preserve cell positions and states across updates.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.Concurrent;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication.TestKit;

/// <summary>
/// 在 ControlledSessionLifetime 中隔离 ControlledSessionFactory 的指示灯与点阵。
/// <para>Isolates indicator cells for ControlledSessionFactory within ControlledSessionLifetime.</para>
/// </summary>
/// <param name="create">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
public sealed class ControlledSessionFactory(Func<CommunicationDeviceDefinition, CommunicationSessionId, ICommunicationSessionLifetime> create)
    : ICommunicationSessionFactory
{
    private int _calls;
    /// <summary>
    /// 供 ControlledSessionFactory 核对 Create Calls 的当前观测值，并发更新后应重新读取。
    /// <para>Observed create calls in ControlledSessionFactory. Read again after concurrent updates.</para>
    /// </summary>
    public int CreateCalls => Volatile.Read(ref _calls);
    /// <inheritdoc />
    /// <remarks>
    /// 校验配置并返回独立会话，创建时不得提前占用设备通道。
    /// <para>Validates configuration and returns an independent session without opening the device channel.</para>
    /// </remarks>
    public ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId session)
    { Interlocked.Increment(ref _calls); return create(definition, session); }
}
