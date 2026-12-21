// ============================================================================
// 文件名称 / File Name   : IDfuiNavigationServiceFactory.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiNavigationService.cs 拆分 / Extracted from IDfuiNavigationService.cs
// 功能说明 / Description : 为 IDfuiNavigationService 提供 Create 操作，调用范围由 IDfuiNavigationServiceFactory 限定。
//                          Provides Create operations for IDfuiNavigationService through IDfuiNavigationServiceFactory.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 NavigationService 的数据边界。
//                          Coordinates data exchanged with NavigationService in Hosting.
// 关键约束 / Constraints : 导航标识独立于显示名称，页面退出后停止响应旧事件。
//                          Keep navigation keys independent of labels and detach handlers on exit.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;

namespace WinUI.DFUI.Hosting;

/// <summary>
/// 在 NavigationService 中隔离 IDfuiNavigationServiceFactory 的页面导航与选中状态。
/// <para>Creates a navigation service for an empty Frame owned by the window.</para>
/// </summary>
public interface IDfuiNavigationServiceFactory
{
    /// <summary>
    /// 校验配置并返回独立会话，创建时不得提前占用设备通道。
    /// <para>Validates configuration and returns an independent session without opening the device channel.</para>
    /// </summary>
    /// <param name="frame">传给 Create 的 Frame 输入。 / Frame input to Create.</param>
    /// <returns>供调用方继续处理的 IDfuiNavigationService 结果。 / IDfuiNavigationService result for the caller of create.</returns>
    IDfuiNavigationService Create(Frame frame);
}
