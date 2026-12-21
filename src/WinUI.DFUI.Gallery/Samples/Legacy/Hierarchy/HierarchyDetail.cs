// ============================================================================
// 文件名称 / File Name   : HierarchyDetail.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Hierarchy
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 HierarchyViewModel.cs 拆分 / Extracted from HierarchyViewModel.cs
// 功能说明 / Description : 将 Title, Description 等关联数据传给 HierarchyViewModel，保持同一份上下文。
//                          Groups Title, Description in a single HierarchyDetail context for HierarchyViewModel.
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
/// <param name="Title">本次调用的 Title 输入，按 string 约定处理。 / string input for title in this operation.</param>
/// <param name="Description">本次调用的 Description 输入，按 string 约定处理。 / string input for description in this operation.</param>
public sealed record HierarchyDetail(string Title, string Description);
