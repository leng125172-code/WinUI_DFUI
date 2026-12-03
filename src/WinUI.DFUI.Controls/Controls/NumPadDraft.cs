using System.Globalization;

namespace WinUI.DFUI.Controls;

internal enum NumPadError { None, Incomplete, Range, Integer, Negative, Overflow, Policy }

// Canonical tokens keep multi-character localized signs/separators atomic for editing.
internal sealed class NumPadDraft
{
    internal const int MaximumLength = 384;
    internal string Text { get; private set; } = "";
    internal CultureInfo Culture { get; private set; } = CultureInfo.InvariantCulture;
    internal string Display => (Text.StartsWith('-') ? Culture.NumberFormat.NegativeSign : "")
        + (Text.StartsWith('-') ? Text[1..] : Text).Replace(".", Culture.NumberFormat.NumberDecimalSeparator, StringComparison.Ordinal);

    internal void Reset(double value, CultureInfo culture)
    {
        Culture = CultureInfo.ReadOnly((CultureInfo)culture.Clone());
        Text = double.IsFinite(value) ? Expand(value) : "";
    }

    internal bool Input(string token, bool allowDecimal, bool allowNegative)
    {
        if (token == "-")
        {
            if (!allowNegative || (!Text.StartsWith('-') && Text.Length >= MaximumLength)) return false;
            Text = Text.StartsWith('-') ? Text[1..] : "-" + Text;
            return true;
        }
        if (token == ".")
        {
            if (!allowDecimal || Text.Contains('.') || Text.Length >= MaximumLength) return false;
            Text = Text is "" or "-" ? Text + "0." : Text + ".";
            return true;
        }
        if (token.Length != 1 || token[0] < '0' || token[0] > '9' || Text.Length >= MaximumLength) return false;
        Text += token;
        return true;
    }
    internal void Clear() => Text = "";
    internal void Backspace() { if (Text.Length > 0) Text = Text[..^1]; }

    internal NumPadError Validate(bool allowDecimal, bool allowNegative, double minimum, double maximum, out double value)
    {
        value = double.NaN;
        if (double.IsNaN(minimum) || double.IsNaN(maximum) || minimum > maximum || minimum == double.PositiveInfinity || maximum == double.NegativeInfinity) return NumPadError.Policy;
        if (Text is "" or "-" || Text.EndsWith('.')) return NumPadError.Incomplete;
        if (!double.TryParse(Text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value) || !double.IsFinite(value)
            || (value == 0 && Text.Any(c => c is >= '1' and <= '9'))) return NumPadError.Overflow;
        if (!allowNegative && Text.StartsWith('-')) return NumPadError.Negative;
        if (!allowDecimal && value != Math.Truncate(value)) return NumPadError.Integer;
        if (value < minimum || value > maximum) return NumPadError.Range;
        return NumPadError.None;
    }

    private static string Expand(double value)
    {
        string text = value.ToString("R", CultureInfo.InvariantCulture);
        int exponentAt = text.IndexOf('E');
        if (exponentAt < 0) return text;
        bool negative = text[0] == '-';
        string mantissa = text[(negative ? 1 : 0)..exponentAt];
        int point = mantissa.IndexOf('.');
        int position = (point < 0 ? mantissa.Length : point) + int.Parse(text[(exponentAt + 1)..], CultureInfo.InvariantCulture);
        string digits = mantissa.Replace(".", "", StringComparison.Ordinal);
        string expanded = position <= 0 ? "0." + new string('0', -position) + digits
            : position >= digits.Length ? digits + new string('0', position - digits.Length)
            : digits.Insert(position, ".");
        return (negative ? "-" : "") + expanded;
    }
}
