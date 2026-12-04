namespace WinUI.DFUI.Gallery.Models;

internal readonly record struct GalleryHeaderLayout(bool ShowTitle, bool UseAppearanceFlyout)
{
    internal static GalleryHeaderLayout For(double width) => new(width >= 1100, width < 900);
}
