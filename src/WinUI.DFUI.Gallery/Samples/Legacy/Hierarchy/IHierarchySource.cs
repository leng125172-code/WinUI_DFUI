// ============================================================================
// 文件名称 / File Name   : IHierarchySource.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Hierarchy
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 HierarchyViewModel.cs 拆分 / Extracted from HierarchyViewModel.cs
// 功能说明 / Description : 为 HierarchyViewModel 提供 LoadChildrenAsync, LoadDetailAsync 操作，调用范围由 IHierarchySource 限定。
//                          Provides LoadChildrenAsync, LoadDetailAsync operations for HierarchyViewModel through IHierarchySource.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 HierarchyViewModel。
//                          Map view data and interaction results to HierarchyViewModel.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Gallery.Samples.Legacy.Paging;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Hierarchy;

/// <summary>
/// 在 Hierarchy 中组织 HierarchyViewModel 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for HierarchyViewModel in Hierarchy.</para>
/// </summary>
public interface IHierarchySource
{
    /// <summary>
    /// 在 IHierarchySource 中调度 Load Children，调用方需要观察异步结果及异常。
    /// <para>Coordinates load children in IHierarchySource. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="id">传给 LoadChildrenAsync 的 string 输入。 / string input to LoadChildrenAsync.</param>
    /// <param name="fail">传给 LoadChildrenAsync 的 bool 输入。 / bool input to LoadChildrenAsync.</param>
    /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>异步完成后提供 LoadChildrenAsync 的处理结果。 / Await for the result of load children.</returns>
    Task<IReadOnlyList<HierarchyItem>> LoadChildrenAsync(string id, bool fail, CancellationToken token);
    /// <summary>
    /// 在 IHierarchySource 中调度 Load Detail，调用方需要观察异步结果及异常。
    /// <para>Coordinates load detail in IHierarchySource. Observe completion and failures through the returned operation.</para>
    /// </summary>
    /// <param name="id">传给 LoadDetailAsync 的 string 输入。 / string input to LoadDetailAsync.</param>
    /// <param name="fail">传给 LoadDetailAsync 的 bool 输入。 / bool input to LoadDetailAsync.</param>
    /// <param name="token">传播取消请求，不代表底层工作已结束。 / Requests cancellation without certifying completion.</param>
    /// <returns>异步完成后提供 LoadDetailAsync 的处理结果。 / Await for the result of load detail.</returns>
    Task<HierarchyDetail> LoadDetailAsync(string id, bool fail, CancellationToken token);
}
