// ============================================================================
// 文件名称 / File Name   : NumPadDraftTests.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-03
// 修改记录 / History     : 2026-12-03 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 NumPadDraft 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for NumPadDraft.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-03
// 核心职责 / Core Duty   : 通过独立用例核对数字键盘。
//                          Checks numeric entry using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Controls;

namespace WinUI.DFUI.HostingTests;

/// <summary>
/// 验证 NumPadDraft 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for NumPadDraft.</para>
/// </summary>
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
    /// <summary>
    /// 验证 NumPadDraftTests 的场景 NumPadEmptyDraftCannotCommit，核对触发条件和可观察结果。
    /// <para>Checks that num Pad Empty Draft Cannot Commit.</para>
    /// </summary>
    [TestMethod]
    public void NumPadEmptyDraftCannotCommit() => Assert.AreEqual(NumPadError.Incomplete, Check(Draft(""), out _));
    /// <summary>
    /// 验证 NumPadDraftTests 的场景 NumPadSignOnlyCannotCommit，核对触发条件和可观察结果。
    /// <para>Checks that num Pad Sign Only Cannot Commit.</para>
    /// </summary>
    [TestMethod]
    public void NumPadSignOnlyCannotCommit() => Assert.AreEqual(NumPadError.Incomplete, Check(Draft("-"), out _));
    /// <summary>
    /// 在 NumPadDraft 场景下核对 <c>value</c>，期望结果为 <c>12.5</c>。
    /// <para>Checks that Num Pad Trailing Separator Requires Fraction by comparing <c>value</c> with <c>12.5</c>.</para>
    /// </summary>
    [TestMethod]
    public void NumPadTrailingSeparatorRequiresFraction()
    { var draft = Draft("12."); Assert.AreEqual(NumPadError.Incomplete, Check(draft, out _)); draft.Input("5", true, true); Assert.AreEqual(NumPadError.None, Check(draft, out double value)); Assert.AreEqual(12.5, value); }
    /// <summary>
    /// 在 NumPadDraft 场景下核对 <c>value</c>，期望结果为 <c>-.5</c>。
    /// <para>Checks that Num Pad Decimal Starts With Zero by comparing <c>value</c> with <c>-.5</c>.</para>
    /// </summary>
    [TestMethod]
    public void NumPadDecimalStartsWithZero()
    { var draft = Draft("-."); Assert.AreEqual("-0.", draft.Text); draft.Input("5", true, true); Assert.AreEqual(NumPadError.None, Check(draft, out double value)); Assert.AreEqual(-.5, value); }
    /// <summary>
    /// 验证 NumPadDraftTests 的场景 NumPadOnlyOneSeparatorAccepted，核对触发条件和可观察结果。
    /// <para>Checks that num Pad Only One Separator Accepted.</para>
    /// </summary>
    [TestMethod]
    public void NumPadOnlyOneSeparatorAccepted()
    { var draft = Draft("1.2"); Assert.IsFalse(draft.Input(".", true, true)); Assert.AreEqual("1.2", draft.Text); }
    /// <summary>
    /// 验证 NumPadDraftTests 的场景 NumPadRejectsArbitraryTokens，核对触发条件和可观察结果。
    /// <para>Checks that num Pad Rejects Arbitrary Tokens.</para>
    /// </summary>
    [TestMethod]
    public void NumPadRejectsArbitraryTokens()
    { var draft = Draft("1"); foreach (string token in new[] { "", "12", "e", "+", " ", ",", "９", "NaN", "∞" }) Assert.IsFalse(draft.Input(token, true, true)); Assert.AreEqual("1", draft.Text); }
    /// <summary>
    /// 验证 NumPadDraftTests 的场景 NumPadSignsToggleWithoutLosingFraction，核对触发条件和可观察结果。
    /// <para>Checks that num Pad Signs Toggle Without Losing Fraction.</para>
    /// </summary>
    [TestMethod]
    public void NumPadSignsToggleWithoutLosingFraction()
    { var draft = Draft("12.5"); draft.Input("-", true, true); Assert.AreEqual("-12.5", draft.Text); draft.Input("-", true, true); Assert.AreEqual("12.5", draft.Text); }
    /// <summary>
    /// 验证 NumPadDraftTests 的场景 NumPadIntegerModeRejectsFractionButAllowsIntegralSeed，核对触发条件和可观察结果。
    /// <para>Checks that num Pad Integer Mode Rejects Fraction But Allows Integral Seed.</para>
    /// </summary>
    [TestMethod]
    public void NumPadIntegerModeRejectsFractionButAllowsIntegralSeed()
    { Assert.AreEqual(NumPadError.Integer, Check(Draft("1.2"), out _, decimals: false)); Assert.AreEqual(NumPadError.None, Check(Draft("1.0"), out _, decimals: false)); Assert.IsFalse(Draft("1").Input(".", false, true)); }
    /// <summary>
    /// 验证 NumPadDraftTests 的场景 NumPadUnsignedModeRejectsNegativeSeedAndSignKey，核对触发条件和可观察结果。
    /// <para>Checks that num Pad Unsigned Mode Rejects Negative Seed And Sign Key.</para>
    /// </summary>
    [TestMethod]
    public void NumPadUnsignedModeRejectsNegativeSeedAndSignKey()
    { Assert.AreEqual(NumPadError.Negative, Check(Draft("-1"), out _, negative: false)); Assert.IsFalse(Draft("1").Input("-", true, false)); }
    /// <summary>
    /// 在 NumPadDraft 场景下核对 <c>draft.Text</c>，期望结果为 <c>expected</c>。
    /// <para>Checks that Num Pad Backspace Removes Canonical Tokens by comparing <c>draft.Text</c> with <c>expected</c>.</para>
    /// </summary>
    [TestMethod]
    public void NumPadBackspaceRemovesCanonicalTokens()
    { var draft = Draft("-1.5"); foreach (string expected in new[] { "-1.", "-1", "-", "", "" }) { draft.Backspace(); Assert.AreEqual(expected, draft.Text); } }
    /// <summary>
    /// 验证 NumPadDraftTests 的场景 NumPadClearAllowsFreshEntry，核对触发条件和可观察结果。
    /// <para>Checks that num Pad Clear Allows Fresh Entry.</para>
    /// </summary>
    [TestMethod]
    public void NumPadClearAllowsFreshEntry()
    { var draft = Draft("12"); draft.Clear(); Assert.AreEqual(NumPadError.Incomplete, Check(draft, out _)); draft.Input("5", true, true); Assert.AreEqual("5", draft.Text); }
    /// <summary>
    /// 在 NumPadDraft 场景下核对 <c>actual</c>，期望结果为 <c>11</c>。
    /// <para>Checks that Num Pad Range Is Inclusive And Does Not Clamp by comparing <c>actual</c> with <c>11</c>.</para>
    /// </summary>
    [TestMethod]
    public void NumPadRangeIsInclusiveAndDoesNotClamp()
    { foreach (string text in new[] { "-10", "10" }) Assert.AreEqual(NumPadError.None, Check(Draft(text), out _, -10, 10)); Assert.AreEqual(NumPadError.Range, Check(Draft("11"), out double actual, -10, 10)); Assert.AreEqual(11, actual); }
    /// <summary>
    /// 在 NumPadDraft 场景下核对 <c>value</c>，期望结果为 <c>125</c>。
    /// <para>Checks that Num Pad Intermediate Prefix May Be Out Of Range by comparing <c>value</c> with <c>125</c>.</para>
    /// </summary>
    [TestMethod]
    public void NumPadIntermediatePrefixMayBeOutOfRange()
    { var draft = Draft("1"); Assert.AreEqual(NumPadError.Range, Check(draft, out _, 100, 200)); draft.Input("2", true, true); draft.Input("5", true, true); Assert.AreEqual(NumPadError.None, Check(draft, out double value, 100, 200)); Assert.AreEqual(125, value); }
    /// <summary>
    /// 验证 NumPadDraftTests 的场景 NumPadEqualBoundsRequireExactValue，核对触发条件和可观察结果。
    /// <para>Checks that num Pad Equal Bounds Require Exact Value.</para>
    /// </summary>
    [TestMethod]
    public void NumPadEqualBoundsRequireExactValue()
    { Assert.AreEqual(NumPadError.None, Check(Draft("5"), out _, 5, 5)); Assert.AreEqual(NumPadError.Range, Check(Draft("4"), out _, 5, 5)); }
    /// <summary>
    /// 验证 NumPadDraftTests 的场景 NumPadInvalidBoundsFailClosed，核对触发条件和可观察结果。
    /// <para>Checks that num Pad Invalid Bounds Fail Closed.</para>
    /// </summary>
    [TestMethod]
    public void NumPadInvalidBoundsFailClosed()
    { foreach ((double min, double max) in new[] { (2d, 1d), (double.NaN, 1d), (0d, double.NaN), (double.PositiveInfinity, double.PositiveInfinity), (double.NegativeInfinity, double.NegativeInfinity) }) Assert.AreEqual(NumPadError.Policy, Check(Draft("1"), out _, min, max)); }
    /// <summary>
    /// 在 NumPadDraft 场景下核对 <c>value</c>，期望结果为 <c>expected</c>。
    /// <para>Checks that Num Pad Seed Round Trips Double Range Without Exponent by comparing <c>value</c> with <c>expected</c>.</para>
    /// </summary>
    [TestMethod]
    public void NumPadSeedRoundTripsDoubleRangeWithoutExponent()
    {
        foreach (double expected in new[] { double.Epsilon, -double.Epsilon, double.MaxValue, double.MinValue, 1e-20, 1e20, 1.2345678901234567, -0d })
        { var draft = new NumPadDraft(); draft.Reset(expected, CultureInfo.InvariantCulture); Assert.IsFalse(draft.Text.Contains('E')); Assert.IsTrue(draft.Text.Length <= NumPadDraft.MaximumLength); Assert.AreEqual(NumPadError.None, Check(draft, out double value)); Assert.AreEqual(expected, value); }
    }
    /// <summary>
    /// 验证 NumPadDraftTests 的场景 NumPadNonFiniteSeedsStartEmpty，核对触发条件和可观察结果。
    /// <para>Checks that num Pad Non Finite Seeds Start Empty.</para>
    /// </summary>
    [TestMethod]
    public void NumPadNonFiniteSeedsStartEmpty()
    { foreach (double value in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity }) { var draft = new NumPadDraft(); draft.Reset(value, CultureInfo.InvariantCulture); Assert.AreEqual("", draft.Text); } }
    /// <summary>
    /// 验证 NumPadDraftTests 的场景 NumPadOverflowAndUnderflowCannotSilentlyCommit，核对触发条件和可观察结果。
    /// <para>Checks that num Pad Overflow And Underflow Cannot Silently Commit.</para>
    /// </summary>
    [TestMethod]
    public void NumPadOverflowAndUnderflowCannotSilentlyCommit()
    { Assert.AreEqual(NumPadError.Overflow, Check(Draft(new string('9', 310)), out _)); Assert.AreEqual(NumPadError.Overflow, Check(Draft("0." + new string('0', 330) + "1"), out _)); }
    /// <summary>
    /// 在 NumPadDraft 场景下核对 <c>draft.Text.Length</c>，期望结果为 <c>NumPadDraft.MaximumLength</c>。
    /// <para>Checks that Num Pad Input Length Is Bounded Including Sign by comparing <c>draft.Text.Length</c> with <c>NumPadDraft.MaximumLength</c>.</para>
    /// </summary>
    [TestMethod]
    public void NumPadInputLengthIsBoundedIncludingSign()
    { var draft = Draft(new string('1', NumPadDraft.MaximumLength)); Assert.IsFalse(draft.Input("2", true, true)); Assert.IsFalse(draft.Input("-", true, true)); Assert.IsFalse(draft.Input(".", true, true)); Assert.AreEqual(NumPadDraft.MaximumLength, draft.Text.Length); }
    /// <summary>
    /// 在 NumPadDraft 场景下核对 <c>value</c>，期望结果为 <c>-12.5</c>。
    /// <para>Checks that Num Pad Locale Changes Display But Not Value by comparing <c>value</c> with <c>-12.5</c>.</para>
    /// </summary>
    [TestMethod]
    public void NumPadLocaleChangesDisplayButNotValue()
    { var draft = new NumPadDraft(); draft.Reset(-12.5, CultureInfo.GetCultureInfo("de-DE")); Assert.AreEqual("-12,5", draft.Display); Assert.AreEqual(NumPadError.None, Check(draft, out double value)); Assert.AreEqual(-12.5, value); }
    /// <summary>
    /// 验证 NumPadDraftTests 的场景 NumPadCultureIsCapturedAndMultiCharacterTokensStayAtomic，核对触发条件和可观察结果。
    /// <para>Checks that num Pad Culture Is Captured And Multi Character Tokens Stay Atomic.</para>
    /// </summary>
    [TestMethod]
    public void NumPadCultureIsCapturedAndMultiCharacterTokensStayAtomic()
    {
        var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone(); culture.NumberFormat.NegativeSign = "neg."; culture.NumberFormat.NumberDecimalSeparator = "::";
        var draft = new NumPadDraft(); draft.Reset(-1.5, culture); culture.NumberFormat.NumberDecimalSeparator = ",";
        Assert.AreEqual("neg.1::5", draft.Display); draft.Backspace(); Assert.AreEqual("neg.1::", draft.Display); draft.Backspace(); Assert.AreEqual("neg.1", draft.Display);
    }
    /// <summary>
    /// 验证 NumPadDraftTests 的场景 NumPadPolicyChangesRevalidateTheExistingDraft，核对触发条件和可观察结果。
    /// <para>Checks that num Pad Policy Changes Revalidate The Existing Draft.</para>
    /// </summary>
    [TestMethod]
    public void NumPadPolicyChangesRevalidateTheExistingDraft()
    { var draft = Draft("-12.5"); Assert.AreEqual(NumPadError.None, Check(draft, out _)); Assert.AreEqual(NumPadError.Range, Check(draft, out _, -10, 10)); Assert.AreEqual(NumPadError.Integer, Check(draft, out _, decimals: false)); Assert.AreEqual("-12.5", draft.Text); }
}
