// ============================================================================
// 文件名称 / File Name   : IDevicePageSource.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Paging
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 PagedDevicesViewModel.cs 拆分 / Extracted from PagedDevicesViewModel.cs
// 功能说明 / Description : 为 PagedDevicesViewModel 提供 LoadAsync 操作，调用范围由 IDevicePageSource 限定。
//                          Provides LoadAsync operations for PagedDevicesViewModel through IDevicePageSource.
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
/// 在 Paging 中组织 PagedDevicesViewModel 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for PagedDevicesViewModel in Paging.</para>
/// </summary>
public interface IDevicePageSource
{
    /// <summary>
    /// 在 IDevicePageSource 中调度 Load，调用方需要观察异步结果及异常。
    /// <para>Coordinates load in IDevicePageSource. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>异步完成后提供 LoadAsync 的处理结果。 / Await for the result of load.</returns>
    Task<DevicePage> LoadAsync(DevicePageRequest request, CancellationToken cancellationToken);
}
