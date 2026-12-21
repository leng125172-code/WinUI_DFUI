// ============================================================================
// 文件名称 / File Name   : HierarchyItem.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Hierarchy
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 HierarchyViewModel.cs 拆分 / Extracted from HierarchyViewModel.cs
// 功能说明 / Description : 为 HierarchyViewModel 提供 ToString 操作，调用范围由 HierarchyItem 限定。
//                          Provides ToString operations for HierarchyViewModel through HierarchyItem.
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
/// 在 HierarchyViewModel 中隔离 HierarchyItem 的组件调用与数据传递。
/// <para>Isolates component calls and data flow for HierarchyItem within HierarchyViewModel.</para>
/// </summary>
/// <param name="id">用于关联同一条目的稳定标识，不能用本地化标题替代。 / Stable lookup identifier independent of translated captions.</param>
/// <param name="name">本次调用的 name 输入，按 string 约定处理。 / string input for name in this operation.</param>
/// <param name="canExpand">本次调用的 canExpand 输入，按 bool 约定处理。 / bool input for can expand in this operation.</param>
public sealed class HierarchyItem(string id, string name, bool canExpand) : ObservableObject
{
    private bool _expanded, _loading, _loaded, _unrealized = canExpand;
    private string _status = canExpand ? "尚未加载子项" : "设备节点";
    /// <summary>
    /// 在所属集合内关联记录的标识，避免用界面文本匹配。
    /// <para>Identity for correlating records within the owning collection.</para>
    /// </summary>
    public string Id { get; } = id;
    /// <summary>
    /// 供 HierarchyItem 呈现 Name，不作为持久化标识。
    /// <para>Presentation text for HierarchyItem name. Do not use it as a persisted key.</para>
    /// </summary>
    public string Name { get; } = name;
    /// <summary>
    /// 供 HierarchyItem 在处理 Can Expand 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for can expand in HierarchyItem. Re-evaluate after a state change.</para>
    /// </summary>
    public bool CanExpand { get; } = canExpand;
    /// <summary>
    /// 供 HierarchyItem 处理组件调用与数据传递时使用的 Children，按 ObservableCollection&lt;HierarchyItem&gt; 契约传递。
    /// <para>Carries children as ObservableCollection&lt;HierarchyItem&gt; for component calls and data flow in HierarchyItem.</para>
    /// </summary>
    public ObservableCollection<HierarchyItem> Children { get; } = [];
    /// <summary>
    /// 供 HierarchyItem 在处理 Is Expanded 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is expanded in HierarchyItem. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsExpanded { get => _expanded; set => SetProperty(ref _expanded, value); }
    /// <summary>
    /// 供 HierarchyItem 在处理 Is Loading 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for is loading in HierarchyItem. Re-evaluate after a state change.</para>
    /// </summary>
    public bool IsLoading { get => _loading; internal set => SetProperty(ref _loading, value); }
    /// <summary>
    /// 供 HierarchyItem 在处理 Has Loaded 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for has loaded in HierarchyItem. Re-evaluate after a state change.</para>
    /// </summary>
    public bool HasLoaded { get => _loaded; internal set => SetProperty(ref _loaded, value); }
    /// <summary>
    /// 供 HierarchyItem 在处理 Has Unrealized Children 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for has unrealized children in HierarchyItem. Re-evaluate after a state change.</para>
    /// </summary>
    public bool HasUnrealizedChildren { get => _unrealized; internal set => SetProperty(ref _unrealized, value); }
    /// <summary>
    /// 最近一次观测到的状态，后续操作仍需检查结果。
    /// <para>Most recently observed status, independent of later outcomes.</para>
    /// </summary>
    public string Status { get => _status; internal set => SetProperty(ref _status, value); }
    /// <inheritdoc />
    /// <remarks>
    /// 生成 HierarchyItem 的文本表示，不用作稳定的序列化协议。
    /// <para>Formats HierarchyItem for display without defining a persistence format.</para>
    /// </remarks>
    public override string ToString() => Name;
}
