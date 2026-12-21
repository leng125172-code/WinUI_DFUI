// ============================================================================
// 文件名称 / File Name   : SqliteText.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiSqliteStartupTasks.cs 拆分 / Extracted from DfuiSqliteStartupTasks.cs
// 功能说明 / Description : 为 DfuiSqliteStartupTasks 提供 Get 操作，调用范围由 SqliteText 限定。
//                          Provides Get operations for DfuiSqliteStartupTasks through SqliteText.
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

internal static class SqliteText
{
    private static readonly DfuiStringCatalog Strings = new(typeof(SqliteText).Assembly);

    /// <summary>
    /// 为 SqliteText 约定 Get 的调用边界，依据启动过程的当前状态处理。
    /// <para>Defines the get operation for startup sequencing within SqliteText.</para>
    /// </summary>
    /// <param name="key">传给 Get 的 string 输入。 / string input to Get.</param>
    /// <returns>供调用方继续处理的 string 结果。 / string result for the caller of get.</returns>
    public static string Get(string key) => Strings.Get(key);
}
