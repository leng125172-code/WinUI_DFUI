// ============================================================================
// 文件名称 / File Name   : DfuiSqliteStartupTask.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiSqliteStartupTasks.cs 拆分 / Extracted from DfuiSqliteStartupTasks.cs
// 功能说明 / Description : 为 DfuiSqliteStartupTasks 提供 ExecuteAsync 操作，调用范围由 DfuiSqliteStartupTask 限定。
//                          Provides ExecuteAsync operations for DfuiSqliteStartupTasks through DfuiSqliteStartupTask.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Storage 内协调调用方和 SqliteStartupTasks 的数据边界。
//                          Coordinates data exchanged with SqliteStartupTasks in Storage.
// 关键约束 / Constraints : 加载完成前避免将界面报告为可操作。
//                          Do not report an interactive UI until loading finishes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using WinUI.DFUI.Localization;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Storage;

internal sealed class DfuiSqliteStartupTask(IDfuiSqliteStore sqlite) : IDfuiStartupTask
{
    /// <summary>
    /// 供 DfuiSqliteStartupTask 处理启动过程时使用的 StageName，按 string 契约传递。
    /// <para>Carries stage name as string for startup sequencing in DfuiSqliteStartupTask.</para>
    /// </summary>
    public const string StageName = "DfuiSqlite";
    /// <summary>
    /// 由当前实例的 <c>StageName</c> 计算，读取时以 DfuiSqliteStartupTask 的状态为准。
    /// <para>Derived from <c>StageName</c> in the current DfuiSqliteStartupTask context.</para>
    /// </summary>
    public string Name => StageName;
    /// <summary>
    /// 供 DfuiSqliteStartupTask 处理启动过程时使用的 DependsOn，按 IReadOnlyList&lt;string&gt; 契约传递。
    /// <para>Carries depends on as IReadOnlyList&lt;string&gt; for startup sequencing in DfuiSqliteStartupTask.</para>
    /// </summary>
    public IReadOnlyList<string> DependsOn => ["DfuiStorage"];

    /// <inheritdoc />
    /// <remarks>
    /// 在 DfuiSqliteStartupTask 中执行 Execute，等待 InitializeAsync 返回后再继续后续处理。
    /// <para>Coordinates execute in DfuiSqliteStartupTask, awaiting InitializeAsync before continuing.</para>
    /// </remarks>
    public async Task ExecuteAsync(IProgress<DfuiStartupProgress> progress, CancellationToken cancellationToken)
    {
        progress.Report(new(0, SqliteText.Get("SqliteLoading")));
        await sqlite.InitializeAsync(cancellationToken).ConfigureAwait(false);
        progress.Report(new(1, SqliteText.Get("SqliteReady")));
    }
}
