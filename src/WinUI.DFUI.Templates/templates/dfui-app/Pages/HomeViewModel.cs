// ============================================================================
// 文件名称 / File Name   : HomeViewModel.cs
// 项目/模块 / Module      : DFUI_APP_NAMESPACE.Pages
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 HomePage.xaml.cs 拆分 / Extracted from HomePage.xaml.cs
// 功能说明 / Description : 将 Intro 等关联数据传给 HomePage，保持同一份上下文。
//                          Groups Intro in a single HomeViewModel context for HomePage.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 HomePage。
//                          Map view data and interaction results to HomePage.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUI.DFUI.Controls;
using WinUI.DFUI.Dialogs;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Notifications;
using WinUI.DFUI.Security;
using WinUI.DFUI.Tasks;

namespace DFUI_APP_NAMESPACE.Pages;

/// <summary>
/// 在 HomePage 中隔离 HomeViewModel 的组件调用与数据传递。
/// <para>Isolates component calls and data flow for HomeViewModel within HomePage.</para>
/// </summary>
[Microsoft.UI.Xaml.Data.Bindable]
public sealed class HomeViewModel
{
    /// <summary>
    /// 供 HomeViewModel 处理组件调用与数据传递时使用的 Intro，按 string 契约传递。
    /// <para>Carries intro as string for component calls and data flow in HomeViewModel.</para>
    /// </summary>
    public string Intro => AppText.Get("Intro");
}
