using System.Globalization;
using WinUI.DFUI.Localization;

namespace WinUI.DFUI.Parameters;

internal static class ParameterText
{
    internal static string Get(string key) => DfuiStringCatalog.Core.Get("Parameter" + key);
    internal static string Format(string key, params object?[] values) => string.Format(CultureInfo.CurrentCulture, Get(key), values);
}
