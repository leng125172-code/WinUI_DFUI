namespace WinUI.DFUI.Demo;

internal enum DemoBackdropMode { Default, Mica, Acrylic }

internal static class DemoBackdropPolicy
{
    internal static DemoBackdropMode Resolve(DemoBackdropMode requested, bool windows11,
        bool micaSupported, bool acrylicSupported, bool highContrast)
    {
        if (requested == DemoBackdropMode.Default || highContrast) return DemoBackdropMode.Default;
        if (requested == DemoBackdropMode.Mica && windows11 && micaSupported) return DemoBackdropMode.Mica;
        return acrylicSupported ? DemoBackdropMode.Acrylic : DemoBackdropMode.Default;
    }
}
