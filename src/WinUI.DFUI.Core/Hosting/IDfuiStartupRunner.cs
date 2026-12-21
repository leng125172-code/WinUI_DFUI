// ============================================================================
// 文件名称 / File Name   : IDfuiStartupRunner.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiStartupTask.cs 拆分 / Extracted from IDfuiStartupTask.cs
// 功能说明 / Description : 为 IDfuiStartupTask 提供 RunAsync 操作，调用范围由 IDfuiStartupRunner 限定。
//                          Provides RunAsync operations for IDfuiStartupTask through IDfuiStartupRunner.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 StartupTask 的数据边界。
//                          Coordinates data exchanged with StartupTask in Hosting.
// 关键约束 / Constraints : 加载完成前避免将界面报告为可操作。
//                          Do not report an interactive UI until loading finishes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Localization;
using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace WinUI.DFUI.Hosting;

/// <summary>
/// 在 StartupTask 中隔离 IDfuiStartupRunner 的启动过程。
/// <para>Coordinates startup stages and delivers monotonic progress.</para>
/// </summary>
public interface IDfuiStartupRunner
{
    /// <summary>
    /// 在 IDfuiStartupRunner 中调度 Run，调用方需要观察异步结果及异常。
    /// <para>Coordinates run in IDfuiStartupRunner. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="reportProgress">本次调用使用的 reportProgress 委托，由调用方提供。 / Caller-provided delegate for report progress.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    Task RunAsync(Action<double, string> reportProgress, CancellationToken cancellationToken = default);
}
