using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Windows.System;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Shortcuts;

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

public enum DfuiShortcutStatus { Executed, NotFound, Disabled, Busy, Suppressed, WindowClosed, Cancelled, Failed }

public sealed class DfuiShortcutOptions
{
    /// <summary>Allows unhandled application gestures in a text editor. Native editing gestures remain protected.</summary>
    public bool AllowInTextInput { get; init; }
}

/// <summary>Owns the gestures for one page activation or window feature. Dispose to unregister and cancel its work.</summary>
public interface IDfuiShortcutScope : IDisposable
{
    IDisposable Register(DfuiShortcutGesture gesture, Func<CancellationToken, Task> execute,
        Func<bool>? canExecute = null, DfuiShortcutOptions? options = null);
}

public interface IDfuiShortcutWindow : IDisposable
{
    string WindowId { get; }
    IDfuiShortcutScope CreateScope();
    /// <summary>Suspends this window's DFUI commands until the returned lease is disposed.</summary>
    IDisposable Suppress();
    /// <summary>Invokes an application command on its owning dispatcher. Caller cancellation cancels the wait and command token.</summary>
    Task<DfuiShortcutStatus> InvokeAsync(DfuiShortcutGesture gesture, CancellationToken cancellationToken = default);
}

public interface IDfuiShortcutService
{
    IDfuiShortcutWindow AttachWindow(string windowId, IDfuiDispatcher dispatcher);
    IDfuiShortcutWindow? FindWindow(string windowId);
    /// <summary>Stops accepting invocations and cancels active scopes before host services shut down.</summary>
    void Stop();
}

public static class DfuiShortcutRegistration
{
    public static IServiceCollection AddDfuiShortcuts(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddLogging();
        services.TryAddSingleton<IDfuiShortcutService, DfuiShortcutService>();
        return services;
    }
}

/// <summary>Optional native input bridge. Call on the owning dispatcher; true consumes this unhandled input gesture.</summary>
public interface IDfuiShortcutInputRouter
{
    bool TryInvokeOnUi(DfuiShortcutGesture gesture, bool textInput, out Task<DfuiShortcutStatus> execution);
}
