// ============================================================================
// 文件名称 / File Name   : ICommunicationSessionLifetime.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 初始创建 / Initial creation
//                          2026-12-16 Codex 补充双语契约说明 / Documented the contract in Chinese and English
//                          2026-12-21 Codex 从 ICommunicationSessionFactory.cs 拆分 / Extracted from ICommunicationSessionFactory.cs
// 功能说明 / Description : 约定会话从显式启动到资源释放的顺序。客户端与服务端的具体操作另由各自接口规定。
//                          Defines the lifetime from explicit startup through release. Separate contracts describe client and server operations.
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
/// 约定会话从显式启动到资源释放的顺序。客户端与服务端的具体操作另由各自接口规定。
/// <para>Defines the lifetime from explicit startup through release. Separate contracts describe client and server operations.</para>
/// </summary>
public interface ICommunicationSessionLifetime : IAsyncDisposable
{
    /// <summary>
    /// 由所有者或已启用连接的宿主发起打开，等待通道就绪或打开失败。
    /// <para>The owner or an enabled host initiates opening and waits for readiness or failure.</para>
    /// </summary>
    /// <param name="cancellationToken">请求取消打开操作，不能证明底层读写已停止。 / Requests cancellation without certifying that underlying I/O has stopped.</param>
    /// <returns>就绪时成功完成，打开失败时报告错误的任务。 / A task that completes on readiness or reports an opening failure.</returns>
    Task OpenAsync(CancellationToken cancellationToken);

    /// <summary>
    /// 请求中断传输。打开和停止期间也可并发调用，调用应立即返回，不能同步等待停止完成。
    /// <para>Requests transport interruption even during opening or shutdown. Concurrent calls must return promptly without waiting for shutdown.</para>
    /// </summary>
    void RequestAbort();

    /// <summary>
    /// 停止接收新请求并结束已有读写。释放资源前仍须检查 <see cref="Stopped"/>。
    /// <para>Closes admission and stops I/O. Observe <see cref="Stopped"/> before releasing dependencies.</para>
    /// </summary>
    /// <param name="cancellationToken">取消调用方等待，不得据此提前标记停止。 / Cancels the caller's wait without prematurely signalling shutdown.</param>
    /// <returns>本次停止请求的异步结果。 / The asynchronous result of this shutdown request.</returns>
    Task StopAsync(CancellationToken cancellationToken);

    /// <summary>
    /// 只有在途调用全部结束且会话持有的资源均已释放后，任务才能成功完成。
    /// <para>Successful completion requires every in-flight call to finish and all session-owned resources to be released.</para>
    /// </summary>
    Task Stopped { get; }
}
