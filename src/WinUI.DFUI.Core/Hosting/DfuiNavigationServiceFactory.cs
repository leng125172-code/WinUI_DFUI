// ============================================================================
// 文件名称 / File Name   : DfuiNavigationServiceFactory.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiNavigationService.cs 拆分 / Extracted from IDfuiNavigationService.cs
// 功能说明 / Description : 为 IDfuiNavigationService 提供 Create, InvalidOperationException 操作，调用范围由 DfuiNavigationServiceFactory 限定。
//                          Provides Create, InvalidOperationException operations for IDfuiNavigationService through DfuiNavigationServiceFactory.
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

internal sealed class DfuiNavigationServiceFactory(IDfuiPageFactory pages) : IDfuiNavigationServiceFactory
{
    private readonly ConditionalWeakTable<Frame, DfuiNavigationService> _services = new();

    /// <inheritdoc />
    /// <remarks>
    /// 校验配置并返回独立会话，创建时不得提前占用设备通道。
    /// <para>Validates configuration and returns an independent session without opening the device channel.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">不满足调用要求，触发条件包括 <c>!frame.DispatcherQueue.HasThreadAccess</c>。 / Rejected when a guard holds, including <c>!frame.DispatcherQueue.HasThreadAccess</c>.</exception>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    public IDfuiNavigationService Create(Frame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        // [AI-Note] 先核对线程归属，避免从后台线程直接更新界面。
        // [AI-Note] Check thread affinity before touching UI state from background work.
        if (!frame.DispatcherQueue.HasThreadAccess)
            throw new InvalidOperationException("Create a navigation service on the Frame's UI thread.");
        return _services.GetValue(frame, target => new DfuiNavigationService(target, pages));
    }
}
