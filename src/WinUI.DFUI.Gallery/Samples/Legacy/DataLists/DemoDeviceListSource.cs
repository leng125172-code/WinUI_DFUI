// ============================================================================
// 文件名称 / File Name   : DemoDeviceListSource.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.DataLists
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DeviceListViewModel.cs 拆分 / Extracted from DeviceListViewModel.cs
// 功能说明 / Description : 为 DeviceListViewModel 提供 QueryAsync, DeviceListPage 操作，调用范围由 DemoDeviceListSource 限定。
//                          Provides QueryAsync, DeviceListPage operations for DeviceListViewModel through DemoDeviceListSource.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 DeviceListViewModel。
//                          Map view data and interaction results to DeviceListViewModel.
// 关键约束 / Constraints : 刷新集合后重新核对选中项，避免沿用失效下标。
//                          Recheck selection after collection changes instead of reusing stale indices.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Gallery.Samples.Legacy.Paging;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.DataLists;

/// <summary>
/// 在 DeviceListViewModel 中隔离 DemoDeviceListSource 的列表数据与选择。
/// <para>Demo-only in-memory catalog; filtering/sorting run away from the UI thread.</para>
/// </summary>
public sealed class DemoDeviceListSource : IDeviceListSource
{
    private readonly DeviceListRow[] _rows = Enumerable.Range(1, 10000).Select(i => new DeviceListRow($"ST-{i:00000}", $"装配设备 {i:00000}", $"产线 {i % 4 + 1}")).ToArray();
    /// <summary>
    /// 在 DemoDeviceListSource 中执行 Query，等待 Delay 返回后再继续后续处理。
    /// <para>Coordinates query in DemoDeviceListSource, awaiting Delay before continuing.</para>
    /// </summary>
    /// <param name="query">传给 Take 的 DeviceListQuery 输入。 / DeviceListQuery input to Take.</param>
    /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>异步完成后提供 QueryAsync 的处理结果。 / Await for the result of query.</returns>
    /// <exception cref="System.IO.IOException">不满足调用要求，触发条件包括 <c>query.Fail</c>。 / Rejected when a guard holds, including <c>query.Fail</c>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">QueryAsync 的输入不符合范围或格式要求。 / Invalid input range or format for QueryAsync.</exception>
    public Task<DeviceListPage> QueryAsync(DeviceListQuery query, CancellationToken token) => Task.Run(async () =>
    {
        await Task.Delay(150, token);
        if (query.Fail) throw new IOException("模拟设备列表查询失败，请重试。");
        var filtered = _rows.Where(row => row.Id.Contains(query.Filter, StringComparison.OrdinalIgnoreCase) || row.Name.Contains(query.Filter, StringComparison.OrdinalIgnoreCase) || row.Area.Contains(query.Filter, StringComparison.OrdinalIgnoreCase));
        Func<DeviceListRow, string> key = query.SortKey switch { "Id" => row => row.Id, "Name" => row => row.Name, "Area" => row => row.Area, _ => throw new ArgumentOutOfRangeException(nameof(query.SortKey)) };
        var sorted = (query.Descending ? filtered.OrderByDescending(key, StringComparer.Ordinal) : filtered.OrderBy(key, StringComparer.Ordinal)).ThenBy(row => row.Id, StringComparer.Ordinal).ToArray();
        int count = sorted.Length / query.PageSize + (sorted.Length % query.PageSize == 0 ? 0 : 1);
        int index = count == 0 ? 0 : Math.Min(query.PageIndex, count - 1);
        return new DeviceListPage(index, sorted.Length, sorted.Skip(index * query.PageSize).Take(query.PageSize).Select(row => row with { }).ToArray());
    }, token);
}
