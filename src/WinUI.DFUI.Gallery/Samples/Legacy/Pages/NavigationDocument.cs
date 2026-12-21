// ============================================================================
// 文件名称 / File Name   : NavigationDocument.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 NavigationGalleryViewModel.cs 拆分 / Extracted from NavigationGalleryViewModel.cs
// 功能说明 / Description : 将 Id, EditorId, Title, CanClose 等关联数据传给 NavigationGalleryViewModel，保持同一份上下文。
//                          Groups Id, EditorId, Title, CanClose in a single NavigationDocument context for NavigationGalleryViewModel.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 NavigationGalleryViewModel。
//                          Map view data and interaction results to NavigationGalleryViewModel.
// 关键约束 / Constraints : 导航标识独立于显示名称，页面退出后停止响应旧事件。
//                          Keep navigation keys independent of labels and detach handlers on exit.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

/// <summary>
/// 在 NavigationGalleryViewModel 中隔离 NavigationDocument 的页面导航与选中状态。
/// <para>Isolates page navigation and selection for NavigationDocument within NavigationGalleryViewModel.</para>
/// </summary>
/// <param name="id">用于关联同一条目的稳定标识，不能用本地化标题替代。 / Stable lookup identifier independent of translated captions.</param>
/// <param name="title">本次调用的 title 输入，按 string 约定处理。 / string input for title in this operation.</param>
/// <param name="canClose">本次调用的 canClose 输入，按 bool 约定处理。 / bool input for can close in this operation.</param>
/// <param name="note">本次调用的 note 输入，按 string 约定处理。 / string input for note in this operation.</param>
[Microsoft.UI.Xaml.Data.Bindable]
public sealed class NavigationDocument(string id, string title, bool canClose, string note) : ObservableObject
{
    private string _note = note;
    /// <summary>
    /// 在所属集合内关联记录的标识，避免用界面文本匹配。
    /// <para>Identity for correlating records within the owning collection.</para>
    /// </summary>
    public string Id { get; } = id;
    /// <summary>
    /// 用于在 NavigationDocument 范围内关联 Editor Id 对应的记录，不能以显示文本替代。
    /// <para>Correlates editor id records within NavigationDocument independently of display text.</para>
    /// </summary>
    public string EditorId => Id + "Editor";
    /// <summary>
    /// 面向用户的标题，不能用于标识持久化记录。
    /// <para>User-facing heading independent of persistent identity.</para>
    /// </summary>
    public string Title { get; } = title;
    /// <summary>
    /// 供 NavigationDocument 在处理 Can Close 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for can close in NavigationDocument. Re-evaluate after a state change.</para>
    /// </summary>
    public bool CanClose { get; } = canClose;
    /// <summary>
    /// 由当前实例的 <c>_note; set =&gt; SetProperty(ref _note, value); }</c> 计算，读取时以 NavigationDocument 的状态为准。
    /// <para>Derived from <c>_note; set =&gt; SetProperty(ref _note, value); }</c> in the current NavigationDocument context.</para>
    /// </summary>
    public string Note { get => _note; set => SetProperty(ref _note, value); }
}
