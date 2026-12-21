// ============================================================================
// 文件名称 / File Name   : IDfuiWritableOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiWritableOptions.cs 拆分 / Extracted from DfuiWritableOptions.cs
// 功能说明 / Description : 处理 WritableOptions 中的表格列与行数据。
//                          Reads merged application settings and persists edits to the local preference file.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Storage 内协调调用方和 WritableOptions 的数据边界。
//                          Coordinates data exchanged with WritableOptions in Storage.
// 关键约束 / Constraints : 显示顺序可能变化，定位数据时使用行或列标识。
//                          Use stable row or column identities across presentation order changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace WinUI.DFUI.Storage;

/// <summary>
/// 处理 WritableOptions 中的表格列与行数据。
/// <para>Reads merged application settings and persists edits to the local preference file.</para>
/// </summary>
/// <typeparam name="T">约束 IDfuiWritableOptions 所用的 T 类型。 / Type used for the T contract in IDfuiWritableOptions.</typeparam>
public interface IDfuiWritableOptions<T> where T : class, new()
{
    /// <summary>
    /// 供 IDfuiWritableOptions 处理表格列与行数据时使用的 Value，按 T 契约传递。
    /// <para>Returns an independent value from the latest configuration revision.</para>
    /// </summary>
    T Value { get; }

    /// <summary>
    /// 在 IDfuiWritableOptions 中调度 Update，调用方需要观察异步结果及异常。
    /// <para>Coordinates update in IDfuiWritableOptions. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="update">本次调用使用的 update 委托，由调用方提供。 / Caller-provided delegate for update.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    Task UpdateAsync(Action<T> update, CancellationToken cancellationToken = default);
}
