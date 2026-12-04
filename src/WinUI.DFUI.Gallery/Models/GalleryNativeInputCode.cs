using System.Security;

namespace WinUI.DFUI.Gallery.Models;

public static class GalleryNativeInputCode
{
    public static string Xaml(string on, string off) =>
        "<StackPanel Spacing=\"12\"><TextBox Text=\"LINE-A\"/><NumberBox Value=\"35\"/>" +
        "<ToggleSwitch OnContent=\"" + SecurityElement.Escape(on) + "\" OffContent=\"" + SecurityElement.Escape(off) + "\"/>" +
        "<CheckBox Content=\"LINE-A\"/><ComboBox SelectedIndex=\"0\"><x:String>LINE-A</x:String><x:String>LINE-B</x:String></ComboBox></StackPanel>";
}
