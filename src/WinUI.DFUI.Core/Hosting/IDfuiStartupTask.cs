// ============================================================================
// 文件名称 / File Name   : IDfuiStartupTask.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 StartupTask 中的启动过程。
//                          Handles startup sequencing in StartupTask.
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
/// 处理 StartupTask 中的启动过程。
/// <para>A discrete initialization stage executed before the industrial workbench is revealed.</para>
/// </summary>
public interface IDfuiStartupTask
{
    /// <summary>
    /// 供 IDfuiStartupTask 呈现 Name，不作为持久化标识。
    /// <para>Presentation text for IDfuiStartupTask name. Do not use it as a persisted key.</para>
    /// </summary>
    string Name { get; }
    /// <summary>
    /// 由当前实例的 <c>0</c> 计算，读取时以 IDfuiStartupTask 的状态为准。
    /// <para>Derived from <c>0</c> in the current IDfuiStartupTask context.</para>
    /// </summary>
    int Order => 0;

    /// <summary>
    /// 由当前实例的 <c>1</c> 计算，读取时以 IDfuiStartupTask 的状态为准。
    /// <para>Relative share of overall startup progress.</para>
    /// </summary>
    double Weight => 1;

    /// <summary>
    /// 由当前实例的 <c>[]</c> 计算，读取时以 IDfuiStartupTask 的状态为准。
    /// <para>Names of stages that must complete before this stage starts.</para>
    /// </summary>
    IReadOnlyList<string> DependsOn => [];

    /// <summary>
    /// 供 IDfuiStartupTask 在处理 Requires Ui Thread 条件时选择分支，状态变化后需重新判断。
    /// <para>Opt in for stages that must access a WinUI object. Other stages execute on worker threads.</para>
    /// </summary>
    bool RequiresUiThread => false;

    /// <summary>
    /// 在 IDfuiStartupTask 中调度 Execute，调用方需要观察异步结果及异常。
    /// <para>Coordinates execute in IDfuiStartupTask. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="progress">传给 ExecuteAsync 的 IProgress&lt;DfuiStartupProgress&gt; 输入。 / IProgress&lt;DfuiStartupProgress&gt; input to ExecuteAsync.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    Task ExecuteAsync(IProgress<DfuiStartupProgress> progress, CancellationToken cancellationToken);
}
