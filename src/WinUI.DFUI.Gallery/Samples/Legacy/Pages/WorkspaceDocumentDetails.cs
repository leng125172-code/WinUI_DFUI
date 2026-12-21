// ============================================================================
// 文件名称 / File Name   : WorkspaceDocumentDetails.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 WorkspaceGalleryPage.xaml.cs 拆分 / Extracted from WorkspaceGalleryPage.xaml.cs
// 功能说明 / Description : 将 Id, Title, Hint, Notes 等关联数据传给 WorkspaceGalleryPage，保持同一份上下文。
//                          Groups Id, Title, Hint, Notes in a single WorkspaceDocumentDetails context for WorkspaceGalleryPage.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 WorkspaceGalleryPage。
//                          Map view data and interaction results to WorkspaceGalleryPage.
// 关键约束 / Constraints : 用稳定标识恢复布局，不能按本地化标题匹配。
//                          Restore layout using stable identifiers rather than translated titles.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Gallery.Samples.Legacy.Localization;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Pages;

/// <summary>
/// 在 WorkspaceGalleryPage 中隔离 WorkspaceDocumentDetails 的工作区与选项卡布局。
/// <para>Isolates workspace and tab layout for WorkspaceDocumentDetails within WorkspaceGalleryPage.</para>
/// </summary>
/// <param name="id">用于关联同一条目的稳定标识，不能用本地化标题替代。 / Stable lookup identifier independent of translated captions.</param>
/// <param name="title">本次调用的 title 输入，按 string 约定处理。 / string input for title in this operation.</param>
/// <param name="hint">本次调用的 hint 输入，按 string 约定处理。 / string input for hint in this operation.</param>
[Microsoft.UI.Xaml.Data.Bindable]
public sealed class WorkspaceDocumentDetails(string id, string title, string hint) : ObservableObject
{
    private string _notes = "";
    /// <summary>
    /// 在所属集合内关联记录的标识，避免用界面文本匹配。
    /// <para>Identity for correlating records within the owning collection.</para>
    /// </summary>
    public string Id { get; } = id;
    /// <summary>
    /// 面向用户的标题，不能用于标识持久化记录。
    /// <para>User-facing heading independent of persistent identity.</para>
    /// </summary>
    public string Title { get; } = title;
    /// <summary>
    /// 供 WorkspaceDocumentDetails 呈现 Hint，不作为持久化标识。
    /// <para>Presentation text for WorkspaceDocumentDetails hint. Do not use it as a persisted key.</para>
    /// </summary>
    public string Hint { get; } = hint;
    /// <summary>
    /// 由当前实例的 <c>_notes; set =&gt; SetProperty(ref _notes, value); }</c> 计算，读取时以 WorkspaceDocumentDetails 的状态为准。
    /// <para>Derived from <c>_notes; set =&gt; SetProperty(ref _notes, value); }</c> in the current WorkspaceDocumentDetails context.</para>
    /// </summary>
    public string Notes { get => _notes; set => SetProperty(ref _notes, value); }
}
