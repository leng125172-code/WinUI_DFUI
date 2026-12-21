// ============================================================================
// 文件名称 / File Name   : DfuiWindowRestoreBounds.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 WindowRestoreBounds 中的窗口作用域与生命周期。
//                          Handles window scope and lifetime in WindowRestoreBounds.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 WindowRestoreBounds 的数据边界。
//                          Coordinates data exchanged with WindowRestoreBounds in Hosting.
// 关键约束 / Constraints : 窗口关闭后停止操作其界面对象，避免继续持有订阅。
//                          Stop using UI objects and release subscriptions when the window closes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

namespace WinUI.DFUI.Hosting;

/// <summary>Reads an already maximized/minimized window's restore rectangle without changing its state.</summary>
internal static class DfuiWindowRestoreBounds
{
    internal static bool TryRead(Window window, out DfuiWindowBounds bounds)
    {
        bounds = default;
        nint hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
        var placement = new Placement { Length = (uint)Marshal.SizeOf<Placement>() };
        if (!GetWindowPlacement(hwnd, ref placement))
            return false;
        long x = placement.Normal.Left, y = placement.Normal.Top;
        long width = (long)placement.Normal.Right - placement.Normal.Left;
        long height = (long)placement.Normal.Bottom - placement.Normal.Top;
        // WINDOWPLACEMENT uses workspace coordinates for ordinary top-level windows;
        // WS_EX_TOOLWINDOW restore rectangles are already in screen coordinates.
        if ((GetWindowLong(hwnd, -20) & 0x80) == 0)
        {
            var area = DisplayArea.GetFromWindowId(window.AppWindow.Id, DisplayAreaFallback.Nearest);
            if (area is null)
                return false;
            x += (long)area.WorkArea.X - area.OuterBounds.X;
            y += (long)area.WorkArea.Y - area.OuterBounds.Y;
        }
        if (x < int.MinValue || x > int.MaxValue || y < int.MinValue || y > int.MaxValue
            || width <= 0 || width > int.MaxValue || height <= 0 || height > int.MaxValue)
            return false;
        bounds = new((int)x, (int)y, (int)width, (int)height);
        return true;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point {
    /// <summary>
    /// 供 Point 处理窗口作用域与生命周期时使用的 X，按 int 契约传递。
    /// <para>Carries x as int for window scope and lifetime in Point.</para>
    /// </summary>
    public int X, Y; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Rectangle {
    /// <summary>
    /// 供 Rectangle 处理窗口作用域与生命周期时使用的 Left，按 int 契约传递。
    /// <para>Carries left as int for window scope and lifetime in Rectangle.</para>
    /// </summary>
    public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Placement
    {
        /// <summary>
        /// 供 Placement 处理窗口作用域与生命周期时使用的 Length，按 uint 契约传递。
        /// <para>Carries length as uint for window scope and lifetime in Placement.</para>
        /// </summary>
        public uint Length, Flags, ShowCommand;
        /// <summary>
        /// 供 Placement 处理窗口作用域与生命周期时使用的 MinPosition，按 Point 契约传递。
        /// <para>Carries min position as Point for window scope and lifetime in Placement.</para>
        /// </summary>
        public Point MinPosition, MaxPosition;
        /// <summary>
        /// 供 Placement 处理窗口作用域与生命周期时使用的 Normal，按 Rectangle 契约传递。
        /// <para>Carries normal as Rectangle for window scope and lifetime in Placement.</para>
        /// </summary>
        public Rectangle Normal;
    }

    [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowPlacement(nint hwnd, ref Placement placement);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW", ExactSpelling = true)]
    private static extern int GetWindowLong(nint hwnd, int index);
}
