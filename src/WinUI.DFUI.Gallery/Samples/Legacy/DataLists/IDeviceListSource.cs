// ============================================================================
// 文件名称 / File Name   : IDeviceListSource.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.DataLists
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DeviceListViewModel.cs 拆分 / Extracted from DeviceListViewModel.cs
// 功能说明 / Description : 将演示数据及交互结果映射到 DeviceListViewModel。
//                          Map view data and interaction results to DeviceListViewModel.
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
/// 在 DataLists 中组织 DeviceListViewModel 的列表数据与选择。
/// <para>Coordinates list data and selection for DeviceListViewModel in DataLists.</para>
/// </summary>
public interface IDeviceListSource {
/// <summary>
/// 在 IDeviceListSource 中调度 Query，调用方需要观察异步结果及异常。
/// <para>Coordinates query in IDeviceListSource. Observe completion and failures through the returned operation.</para>
/// </summary>
/// <param name="query">传给 QueryAsync 的 DeviceListQuery 输入。 / DeviceListQuery input to QueryAsync.</param>
/// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
/// <returns>异步完成后提供 QueryAsync 的处理结果。 / Await for the result of query.</returns>
Task<DeviceListPage> QueryAsync(DeviceListQuery query, CancellationToken cancellationToken); }
