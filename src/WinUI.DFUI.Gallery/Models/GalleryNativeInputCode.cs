using System.Security;

namespace WinUI.DFUI.Gallery.Models;

public static class GalleryNativeInputCode
{
    public static string Xaml(string on, string off, bool disabled = false)
    {
        string enabled = disabled ? " IsEnabled=\"False\"" : "";
        return
        "<StackPanel Spacing=\"12\"><TextBox" + enabled + " Style=\"{StaticResource DfTextBox}\" Text=\"LINE-A\"/><NumberBox" + enabled + " Style=\"{StaticResource DfNumberBox}\" Value=\"35\"/>" +
        "<ToggleSwitch" + enabled + " Style=\"{StaticResource DfToggleSwitch}\" OnContent=\"" + SecurityElement.Escape(on) + "\" OffContent=\"" + SecurityElement.Escape(off) + "\"/>" +
        "<CheckBox" + enabled + " Style=\"{StaticResource DfCheckBox}\" Content=\"LINE-A\"/><ComboBox" + enabled + " Style=\"{StaticResource DfComboBox}\" SelectedIndex=\"0\"><x:String>LINE-A</x:String><x:String>LINE-B</x:String></ComboBox></StackPanel>";
    }
}
