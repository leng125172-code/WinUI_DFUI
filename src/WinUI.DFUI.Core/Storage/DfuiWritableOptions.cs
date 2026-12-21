// ============================================================================
// 文件名称 / File Name   : DfuiWritableOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 WritableOptions 中的表格列与行数据。
//                          Handles table columns and rows in WritableOptions.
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

internal sealed class DfuiWritableOptions<T>(
    IConfiguration configuration,
    IDfuiConfigStore store,
    string section) : IDfuiWritableOptions<T> where T : class, new()
{
    private static readonly JsonSerializerOptions Serializer = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// 由当前实例的 <c>configuration.GetSection(section).Get&lt;T&gt;() ?? new T()</c> 计算，读取时以 DfuiWritableOptions 的状态为准。
    /// <para>Derived from <c>configuration.GetSection(section).Get&lt;T&gt;() ?? new T()</c> in the current DfuiWritableOptions context.</para>
    /// </summary>
    public T Value => configuration.GetSection(section).Get<T>() ?? new T();

    /// <summary>
    /// 在 DfuiWritableOptions 中调度 Update，调用方需要观察异步结果及异常。
    /// <para>Coordinates update in DfuiWritableOptions. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="update">本次调用使用的 update 委托，由调用方提供。不可为空。 / Caller-provided delegate for update. Required.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>用于观察本次操作完成或失败的任务。 / Await to observe completion or failure.</returns>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public Task UpdateAsync(Action<T> update, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(update);
        return store.UpdateAsync(settings =>
        {
            T value = Value;
            update(value);
            settings.CustomSections[section] = JsonSerializer.SerializeToElement(value, Serializer);
        }, cancellationToken);
    }
}
