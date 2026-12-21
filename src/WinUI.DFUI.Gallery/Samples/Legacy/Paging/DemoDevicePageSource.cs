// ============================================================================
// 文件名称 / File Name   : DemoDevicePageSource.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Paging
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 PagedDevicesViewModel.cs 拆分 / Extracted from PagedDevicesViewModel.cs
// 功能说明 / Description : 为 PagedDevicesViewModel 提供 LoadAsync, new 操作，调用范围由 DemoDevicePageSource 限定。
//                          Provides LoadAsync, new operations for PagedDevicesViewModel through DemoDevicePageSource.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 PagedDevicesViewModel。
//                          Map view data and interaction results to PagedDevicesViewModel.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Paging;

/// <summary>
/// 在 PagedDevicesViewModel 中隔离 DemoDevicePageSource 的组件调用与数据传递。
/// <para>Demo-only local source. The slow second page deliberately ignores cancellation to exercise latest-wins behavior.</para>
/// </summary>
public sealed class DemoDevicePageSource : IDevicePageSource
{
    /// <summary>
    /// 在 DemoDevicePageSource 中执行 Load，等待 Delay 返回后再继续后续处理。
    /// <para>Coordinates load in DemoDevicePageSource, awaiting Delay before continuing.</para>
    /// </summary>
    /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>异步完成后提供 LoadAsync 的处理结果。 / Await for the result of load.</returns>
    /// <exception cref="System.IO.IOException">不满足调用要求，触发条件包括 <c>request.Fail</c>。 / Rejected when a guard holds, including <c>request.Fail</c>.</exception>
    public async Task<DevicePage> LoadAsync(DevicePageRequest request, CancellationToken cancellationToken)
    {
        await Task.Delay(request.PageIndex == 1 ? 1000 : 250, request.PageIndex == 1 ? CancellationToken.None : cancellationToken);
        if (request.Fail) throw new IOException("模拟设备读取失败，请重试。");
        int total = request.Empty ? 0 : 23;
        int count = total / request.PageSize + (total % request.PageSize == 0 ? 0 : 1);
        int index = count == 0 ? 0 : Math.Min(request.PageIndex, count - 1);
        var rows = Enumerable.Range(index * request.PageSize + 1, Math.Min(request.PageSize, total - index * request.PageSize))
            .Select(i => new DeviceRow($"ST-{i:00}", $"装配工位 {i:00}")).ToArray();
        return new(index, total, rows);
    }
}
