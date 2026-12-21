// ============================================================================
// 文件名称 / File Name   : CommunicationSupervisorState.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationSupervisor.cs 拆分 / Extracted from CommunicationSupervisor.cs
// 功能说明 / Description : 表示宿主整体状态，必需设备重连与可选设备离线分别报告。
//                          Host state distinguishing a required reconnect from loss of an optional device.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 区分首次就绪、后台退出和资源释放三个完成条件。
//                          Track initial readiness, worker termination and resource release separately.
// 关键约束 / Constraints : 按设备和连接代次处理事件，防止旧连接覆盖新状态。
//                          Fence events by device and generation to reject stale updates.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Threading.Channels;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

/// <summary>
/// 表示宿主整体状态，必需设备重连与可选设备离线分别报告。
/// <para>Host state distinguishing a required reconnect from loss of an optional device.</para>
/// </summary>
public enum CommunicationSupervisorState {
    /// <summary>已完成构造，尚不能据此认定就绪。 / Constructed without a readiness guarantee.</summary>
    Created,
    /// <summary>未启用，不能发起该操作。 / is disabled. Do not start this operation.</summary>
    Disabled,
    /// <summary>初始化尚在进行，暂不能假定可用。 / Initialization in progress, readiness not confirmed.</summary>
    Starting,
    /// <summary>所有已配置设备均在线。 / All configured devices are online.</summary>
    Running,
    /// <summary>正在结束已有工作，不应接纳新请求。 / Outstanding work is draining. Avoid new admissions.</summary>
    Stopping,
    /// <summary>已结束本次生命周期。 / The current lifetime has ended.</summary>
    Stopped,
    /// <summary>处理未成功，需保留故障信息。 / Processing failed. Preserve failure evidence.</summary>
    Faulted,
    /// <summary>至少一台必需设备尚未恢复在线，新操作暂不接纳。 / At least one required device remains offline, blocking new admissions.</summary>
    Reconnecting,
    /// <summary>必需设备均在线，仍有可选设备未上线。 / All required devices are online but at least one optional device is unavailable.</summary>
    Degraded }
