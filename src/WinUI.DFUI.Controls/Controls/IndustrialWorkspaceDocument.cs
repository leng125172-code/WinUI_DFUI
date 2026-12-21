// ============================================================================
// 文件名称 / File Name   : IndustrialWorkspaceDocument.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IndustrialWorkspaceModel.cs 拆分 / Extracted from IndustrialWorkspaceModel.cs
// 功能说明 / Description : 将 Id, Title, Content, CanClose 等关联数据传给 IndustrialWorkspaceModel，保持同一份上下文。
//                          Groups Id, Title, Content, CanClose in a single IndustrialWorkspaceDocument context for IndustrialWorkspaceModel.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 WorkspaceModel。
//                          Map view data and interaction results to WorkspaceModel.
// 关键约束 / Constraints : 用稳定标识恢复布局，不能按本地化标题匹配。
//                          Restore layout using stable identifiers rather than translated titles.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 WorkspaceModel 中隔离 IndustrialWorkspaceDocument 的工作区与选项卡布局。
/// <para>A runtime document. Only its stable ID, never Content or Title, is saved in a layout.</para>
/// </summary>
[Microsoft.UI.Xaml.Data.Bindable]
public sealed class IndustrialWorkspaceDocument
{
    /// <summary>
    /// 为 IndustrialWorkspaceDocument 绑定本次使用的依赖与初始条件（id, title, content, canClose）。
    /// <para>Initializes IndustrialWorkspaceDocument with the supplied id, title, content, canClose context.</para>
    /// </summary>
    /// <param name="id">用于初始化 Id 的 string 值。 / string value used to initialize Id.</param>
    /// <param name="title">用于初始化 Title 的 string 值。不可为空。 / string value used to initialize Title. Required.</param>
    /// <param name="content">用于初始化 Content 的 object? 值。省略时为 <c>null</c>。 / object? value used to initialize Content. Defaults to <c>null</c>.</param>
    /// <param name="canClose">用于初始化 CanClose 的 bool 值。省略时为 <c>true</c>。 / bool value used to initialize CanClose. Defaults to <c>true</c>.</param>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>title.Length &gt; 512</c>。 / Rejected when a guard holds, including <c>title.Length &gt; 512</c>.</exception>
    public IndustrialWorkspaceDocument(string id, string title, object? content = null, bool canClose = true)
    {
        WorkspaceLayoutRules.ValidateId(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        if (title.Length > 512) throw new ArgumentOutOfRangeException(nameof(title));
        Id = id; Title = title; Content = content; CanClose = canClose;
    }
    /// <summary>
    /// 在所属集合内关联记录的标识，避免用界面文本匹配。
    /// <para>Identity for correlating records within the owning collection.</para>
    /// </summary>
    public string Id { get; }
    /// <summary>
    /// 面向用户的标题，不能用于标识持久化记录。
    /// <para>User-facing heading independent of persistent identity.</para>
    /// </summary>
    public string Title { get; }
    /// <summary>
    /// 供 IndustrialWorkspaceDocument 处理工作区与选项卡布局时使用的 Content，按 object? 契约传递。
    /// <para>Carries content as object? for workspace and tab layout in IndustrialWorkspaceDocument.</para>
    /// </summary>
    public object? Content { get; }
    /// <summary>
    /// 供 IndustrialWorkspaceDocument 在处理 Can Close 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for can close in IndustrialWorkspaceDocument. Re-evaluate after a state change.</para>
    /// </summary>
    public bool CanClose { get; }
}
