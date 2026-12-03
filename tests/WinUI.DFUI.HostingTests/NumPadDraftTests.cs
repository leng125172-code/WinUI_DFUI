using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Controls;

namespace WinUI.DFUI.HostingTests;

[TestClass]
public sealed class NumPadDraftTests
{
    private static NumPadDraft Draft(string tokens)
    {
        var draft = new NumPadDraft(); draft.Reset(double.NaN, CultureInfo.InvariantCulture);
        foreach (char token in tokens) Assert.IsTrue(draft.Input(token.ToString(), true, true));
        return draft;
    }
    private static NumPadError Check(NumPadDraft draft, out double value, double minimum = double.NegativeInfinity, double maximum = double.PositiveInfinity, bool decimals = true, bool negative = true)
        => draft.Validate(decimals, negative, minimum, maximum, out value);
    [TestMethod]
    public void NumPadEmptyDraftCannotCommit() => Assert.AreEqual(NumPadError.Incomplete, Check(Draft(""), out _));
    [TestMethod]
    public void NumPadSignOnlyCannotCommit() => Assert.AreEqual(NumPadError.Incomplete, Check(Draft("-"), out _));
    [TestMethod]
    public void NumPadTrailingSeparatorRequiresFraction()
    { var draft = Draft("12."); Assert.AreEqual(NumPadError.Incomplete, Check(draft, out _)); draft.Input("5", true, true); Assert.AreEqual(NumPadError.None, Check(draft, out double value)); Assert.AreEqual(12.5, value); }
    [TestMethod]
    public void NumPadDecimalStartsWithZero()
    { var draft = Draft("-."); Assert.AreEqual("-0.", draft.Text); draft.Input("5", true, true); Assert.AreEqual(NumPadError.None, Check(draft, out double value)); Assert.AreEqual(-.5, value); }
    [TestMethod]
    public void NumPadOnlyOneSeparatorAccepted()
    { var draft = Draft("1.2"); Assert.IsFalse(draft.Input(".", true, true)); Assert.AreEqual("1.2", draft.Text); }
    [TestMethod]
    public void NumPadRejectsArbitraryTokens()
    { var draft = Draft("1"); foreach (string token in new[] { "", "12", "e", "+", " ", ",", "９", "NaN", "∞" }) Assert.IsFalse(draft.Input(token, true, true)); Assert.AreEqual("1", draft.Text); }
    [TestMethod]
    public void NumPadSignsToggleWithoutLosingFraction()
    { var draft = Draft("12.5"); draft.Input("-", true, true); Assert.AreEqual("-12.5", draft.Text); draft.Input("-", true, true); Assert.AreEqual("12.5", draft.Text); }
    [TestMethod]
    public void NumPadIntegerModeRejectsFractionButAllowsIntegralSeed()
    { Assert.AreEqual(NumPadError.Integer, Check(Draft("1.2"), out _, decimals: false)); Assert.AreEqual(NumPadError.None, Check(Draft("1.0"), out _, decimals: false)); Assert.IsFalse(Draft("1").Input(".", false, true)); }
    [TestMethod]
    public void NumPadUnsignedModeRejectsNegativeSeedAndSignKey()
    { Assert.AreEqual(NumPadError.Negative, Check(Draft("-1"), out _, negative: false)); Assert.IsFalse(Draft("1").Input("-", true, false)); }
    [TestMethod]
    public void NumPadBackspaceRemovesCanonicalTokens()
    { var draft = Draft("-1.5"); foreach (string expected in new[] { "-1.", "-1", "-", "", "" }) { draft.Backspace(); Assert.AreEqual(expected, draft.Text); } }
    [TestMethod]
    public void NumPadClearAllowsFreshEntry()
    { var draft = Draft("12"); draft.Clear(); Assert.AreEqual(NumPadError.Incomplete, Check(draft, out _)); draft.Input("5", true, true); Assert.AreEqual("5", draft.Text); }
    [TestMethod]
    public void NumPadRangeIsInclusiveAndDoesNotClamp()
    { foreach (string text in new[] { "-10", "10" }) Assert.AreEqual(NumPadError.None, Check(Draft(text), out _, -10, 10)); Assert.AreEqual(NumPadError.Range, Check(Draft("11"), out double actual, -10, 10)); Assert.AreEqual(11, actual); }
    [TestMethod]
    public void NumPadIntermediatePrefixMayBeOutOfRange()
    { var draft = Draft("1"); Assert.AreEqual(NumPadError.Range, Check(draft, out _, 100, 200)); draft.Input("2", true, true); draft.Input("5", true, true); Assert.AreEqual(NumPadError.None, Check(draft, out double value, 100, 200)); Assert.AreEqual(125, value); }
    [TestMethod]
    public void NumPadEqualBoundsRequireExactValue()
    { Assert.AreEqual(NumPadError.None, Check(Draft("5"), out _, 5, 5)); Assert.AreEqual(NumPadError.Range, Check(Draft("4"), out _, 5, 5)); }
    [TestMethod]
    public void NumPadInvalidBoundsFailClosed()
    { foreach ((double min, double max) in new[] { (2d, 1d), (double.NaN, 1d), (0d, double.NaN), (double.PositiveInfinity, double.PositiveInfinity), (double.NegativeInfinity, double.NegativeInfinity) }) Assert.AreEqual(NumPadError.Policy, Check(Draft("1"), out _, min, max)); }
    [TestMethod]
    public void NumPadSeedRoundTripsDoubleRangeWithoutExponent()
    {
        foreach (double expected in new[] { double.Epsilon, -double.Epsilon, double.MaxValue, double.MinValue, 1e-20, 1e20, 1.2345678901234567, -0d })
        { var draft = new NumPadDraft(); draft.Reset(expected, CultureInfo.InvariantCulture); Assert.IsFalse(draft.Text.Contains('E')); Assert.IsTrue(draft.Text.Length <= NumPadDraft.MaximumLength); Assert.AreEqual(NumPadError.None, Check(draft, out double value)); Assert.AreEqual(expected, value); }
    }
    [TestMethod]
    public void NumPadNonFiniteSeedsStartEmpty()
    { foreach (double value in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity }) { var draft = new NumPadDraft(); draft.Reset(value, CultureInfo.InvariantCulture); Assert.AreEqual("", draft.Text); } }
    [TestMethod]
    public void NumPadOverflowAndUnderflowCannotSilentlyCommit()
    { Assert.AreEqual(NumPadError.Overflow, Check(Draft(new string('9', 310)), out _)); Assert.AreEqual(NumPadError.Overflow, Check(Draft("0." + new string('0', 330) + "1"), out _)); }
    [TestMethod]
    public void NumPadInputLengthIsBoundedIncludingSign()
    { var draft = Draft(new string('1', NumPadDraft.MaximumLength)); Assert.IsFalse(draft.Input("2", true, true)); Assert.IsFalse(draft.Input("-", true, true)); Assert.IsFalse(draft.Input(".", true, true)); Assert.AreEqual(NumPadDraft.MaximumLength, draft.Text.Length); }
    [TestMethod]
    public void NumPadLocaleChangesDisplayButNotValue()
    { var draft = new NumPadDraft(); draft.Reset(-12.5, CultureInfo.GetCultureInfo("de-DE")); Assert.AreEqual("-12,5", draft.Display); Assert.AreEqual(NumPadError.None, Check(draft, out double value)); Assert.AreEqual(-12.5, value); }
    [TestMethod]
    public void NumPadCultureIsCapturedAndMultiCharacterTokensStayAtomic()
    {
        var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone(); culture.NumberFormat.NegativeSign = "neg."; culture.NumberFormat.NumberDecimalSeparator = "::";
        var draft = new NumPadDraft(); draft.Reset(-1.5, culture); culture.NumberFormat.NumberDecimalSeparator = ",";
        Assert.AreEqual("neg.1::5", draft.Display); draft.Backspace(); Assert.AreEqual("neg.1::", draft.Display); draft.Backspace(); Assert.AreEqual("neg.1", draft.Display);
    }
    [TestMethod]
    public void NumPadPolicyChangesRevalidateTheExistingDraft()
    { var draft = Draft("-12.5"); Assert.AreEqual(NumPadError.None, Check(draft, out _)); Assert.AreEqual(NumPadError.Range, Check(draft, out _, -10, 10)); Assert.AreEqual(NumPadError.Integer, Check(draft, out _, decimals: false)); Assert.AreEqual("-12.5", draft.Text); }
}
