using WinUI.DFUI.Localization;

namespace WinUI.DFUI.Controls;

internal static class ControlsText
{
    private static readonly DfuiStringCatalog Strings = new(typeof(ControlsText).Assembly);

    public static string Get(string key) => Strings.Get(key);
}
