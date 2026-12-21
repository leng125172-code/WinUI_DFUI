// ============================================================================
// 文件名称 / File Name   : DfuiUnauthorizedMode.cs
// 项目/模块 / Module      : WinUI.DFUI.Controls
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 Access.cs 拆分 / Extracted from Access.cs
// 功能说明 / Description : 区分 Access 中的 Disable, Collapse 等取值，供调用方选择处理分支。
//                          Distinguishes Disable, Collapse in Access for callers handling each case.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将界面数据及交互结果映射到 Access。
//                          Map view data and interaction results to Access.
// 关键约束 / Constraints : 权限变化时重新核对当前窗口的会话。
//                          Re-evaluate the current window session when permissions change.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Controls;

/// <summary>
/// 在 Controls 中组织 Access 的控件访问权限。
/// <para>Controls how an element responds to denied access.</para>
/// </summary>
public enum DfuiUnauthorizedMode
{
    /// <summary>保留布局位置，禁止未授权交互。 / Keep the layout slot but block unauthorized interaction.</summary>
    Disable,
    /// <summary>隐藏未授权内容并释放布局空间。 / Hide unauthorized content and release its layout space.</summary>
    Collapse
}
