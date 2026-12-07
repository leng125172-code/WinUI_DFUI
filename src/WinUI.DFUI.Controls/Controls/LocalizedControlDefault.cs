using Microsoft.UI.Xaml;

namespace WinUI.DFUI.Controls;

// Own only the default value we supplied. Preserve local values (including null),
// bindings and nonempty style values present before we supply a local default.
internal sealed class LocalizedControlDefault(DependencyProperty property)
{
    private DependencyObject? _target;
    private string? _last;
    private bool _owned;
    internal void Apply(DependencyObject target, string value)
    {
        if (!ReferenceEquals(_target, target)) { _target = target; _last = null; _owned = false; }
        object local = target.ReadLocalValue(property);
        if (local != DependencyProperty.UnsetValue && (!_owned || !Equals(local, _last))) return;
        if (local == DependencyProperty.UnsetValue && target.GetValue(property) is { } current && !Equals(current, "")) return;
        target.SetValue(property, value);
        _last = value;
        _owned = true;
    }
}
