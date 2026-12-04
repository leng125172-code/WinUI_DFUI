namespace WinUI.DFUI.Gallery.Models;

internal static class GalleryWindowCode
{
    internal const string Context = "var window = WinUI.DFUI.Controls.DfuiDialogs.FindWindowContext(this)\n" +
        "    ?? throw new System.InvalidOperationException(\"Attach a DFUI window before running this sample.\");\n";
}
