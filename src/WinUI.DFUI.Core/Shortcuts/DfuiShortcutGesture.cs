// ============================================================================
// 文件名称 / File Name   : DfuiShortcutGesture.cs
// 项目/模块 / Module      : WinUI.DFUI.Shortcuts
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiShortcutService.cs 拆分 / Extracted from IDfuiShortcutService.cs
// 功能说明 / Description : 处理 ShortcutService 中的快捷键路由。
//                          Handles shortcut dispatch in ShortcutService.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Shortcuts 内协调调用方和 ShortcutService 的数据边界。
//                          Coordinates data exchanged with ShortcutService in Shortcuts.
// 关键约束 / Constraints : 按活动窗口和焦点匹配，避免一次按键触发多个操作。
//                          Scope dispatch to the active window and focus to prevent duplicate execution.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Windows.System;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Shortcuts;

/// <summary>
/// 处理 ShortcutService 中的快捷键路由。
/// <para>Handles shortcut dispatch in ShortcutService.</para>
/// </summary>
/// <param name="Key">用于关联同一条目的稳定标识，不能用本地化标题替代。 / Stable lookup identifier independent of translated captions.</param>
/// <param name="Modifiers">与主键组合判定快捷键的修饰键集合。省略时为 <c>VirtualKeyModifiers.None</c>。 / Modifier keys matched together with the primary shortcut key. Defaults to <c>VirtualKeyModifiers.None</c>.</param>
public readonly record struct DfuiShortcutGesture(VirtualKey Key, VirtualKeyModifiers Modifiers = VirtualKeyModifiers.None)
{
    internal bool IsSupported => Enum.IsDefined(Key) && (int)Key is >= 8 and <= 254
        && Key is not (VirtualKey.Shift or VirtualKey.Control or VirtualKey.Menu or VirtualKey.LeftWindows or VirtualKey.RightWindows
            or VirtualKey.LeftShift or VirtualKey.RightShift or VirtualKey.LeftControl or VirtualKey.RightControl or VirtualKey.LeftMenu or VirtualKey.RightMenu)
        && (Modifiers & ~(VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu | VirtualKeyModifiers.Shift)) == 0
        && ((Modifiers & (VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu)) != 0 || (int)Key is >= 112 and <= 135)
        && !(Modifiers == VirtualKeyModifiers.Menu && Key is VirtualKey.Tab or VirtualKey.F4 or VirtualKey.Escape or VirtualKey.Space)
        && !(Modifiers == VirtualKeyModifiers.Control && Key == VirtualKey.Escape)
        && !(Modifiers == (VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu) && Key == VirtualKey.Delete);

    internal void Validate()
    {
        if (!IsSupported)
            throw new ArgumentException("Use a supported function key or Ctrl/Alt gesture without a reserved operating-system combination.");
    }

    internal bool IsProtectedEditingGesture => (Modifiers & (VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu)) == (VirtualKeyModifiers.Control | VirtualKeyModifiers.Menu)
        || (Modifiers & VirtualKeyModifiers.Control) != 0
        && Key is VirtualKey.A or VirtualKey.C or VirtualKey.V or VirtualKey.X or VirtualKey.Y or VirtualKey.Z
            or VirtualKey.Space or VirtualKey.Insert or VirtualKey.Delete or VirtualKey.Back
            or VirtualKey.Left or VirtualKey.Right or VirtualKey.Up or VirtualKey.Down or VirtualKey.Home or VirtualKey.End
            or VirtualKey.PageUp or VirtualKey.PageDown;
}
