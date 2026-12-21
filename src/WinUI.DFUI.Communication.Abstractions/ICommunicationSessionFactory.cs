// ============================================================================
// 文件名称 / File Name   : ICommunicationSessionFactory.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
// 功能说明 / Description : 规定通讯会话由谁创建、打开和释放。
//                          Defines ownership from session construction through release.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 将会话的资源生命周期与点位读写、协议编解码分开。
//                          Separates resource ownership from point operations and protocol codecs.
// 关键约束 / Constraints : 创建期间不能打开端口，取消等待不能作为资源释放的凭据。
//                          Construction cannot open a port. Cancelling a wait does not prove release.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 为单个所有者创建尚未连接的会话，每个会话独立持有其传输资源。
/// <para>Creates an unopened session for one owner. Each session owns its transport resources independently.</para>
/// </summary>
/// <remarks>
/// 构造工厂和创建会话时均不得打开传输通道。调用方须保留工厂依赖，直到会话完成且资源释放成功。
/// <para>Neither constructor nor factory call opens a transport. The caller retains dependencies until completion and successful release.</para>
/// </remarks>
public interface ICommunicationSessionFactory
{
    /// <summary>
    /// 绑定设备配置与本次连接标识，实际连接由所有者显式发起。
    /// <para>Binds configuration to one connection generation. The owner explicitly starts the connection.</para>
    /// </summary>
    /// <param name="definition">本次连接使用的设备及资源配置。 / Device and resource settings for this connection.</param>
    /// <param name="session">区分同一设备不同连接代次的标识。 / Identity distinguishing successive connections to this device.</param>
    /// <returns>由调用方独占管理、尚未打开的会话。 / An unopened session under the caller's exclusive ownership.</returns>
    ICommunicationSessionLifetime Create(CommunicationDeviceDefinition definition, CommunicationSessionId session);
}
