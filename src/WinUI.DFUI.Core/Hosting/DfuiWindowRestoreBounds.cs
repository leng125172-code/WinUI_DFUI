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
    private struct Point { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Rectangle { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Placement
    {
        public uint Length, Flags, ShowCommand;
        public Point MinPosition, MaxPosition;
        public Rectangle Normal;
    }

    [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowPlacement(nint hwnd, ref Placement placement);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW", ExactSpelling = true)]
    private static extern int GetWindowLong(nint hwnd, int index);
}
