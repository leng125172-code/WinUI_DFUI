// ============================================================================
// 文件名称 / File Name   : AccessWindowContribution.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Controls 中组织 AccessWindowContribution 的控件访问权限。
//                          Coordinates control access policy for AccessWindowContribution in Controls.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 AccessWindowContribution。
//                          Map view data and interaction results to AccessWindowContribution.
// 关键约束 / Constraints : 权限变化时重新核对当前窗口的会话。
//                          Re-evaluate the current window session when permissions change.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Xaml;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Controls;

internal sealed class AccessWindowContribution(IDfuiAuthService auth, IDfuiAuthorizationService authorization) : IDfuiWindowContribution
{
    /// <summary>
    /// 将行为绑定到指定实例的生命周期，解绑时须使用相同的目标。
    /// <para>Binds behavior to one target lifetime. Detach from that same target.</para>
    /// </summary>
    /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
    /// <param name="root">限定查找范围的根对象。 / Root that bounds the lookup.</param>
    public void Attach(Window window, FrameworkElement root) => Access.Attach(root, auth, authorization);

    /// <summary>
    /// 结束当前目标的绑定，避免旧订阅继续影响新实例。
    /// <para>Ends the target association so stale subscriptions cannot affect another instance.</para>
    /// </summary>
    /// <param name="window">持有本次界面上下文的窗口。 / Window owning the current UI context.</param>
    /// <param name="root">限定查找范围的根对象。 / Root that bounds the lookup.</param>
    public void Detach(Window window, FrameworkElement root) => Access.Detach(root);
}
