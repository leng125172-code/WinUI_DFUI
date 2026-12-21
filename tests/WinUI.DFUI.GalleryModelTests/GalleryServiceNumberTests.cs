// ============================================================================
// 文件名称 / File Name   : GalleryServiceNumberTests.cs
// 项目/模块 / Module      : WinUI.DFUI.GalleryModelTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 GalleryServiceNumber 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for GalleryServiceNumber.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将 GalleryModelTests 的实际输出与场景预期比对。
//                          Compare the observed GalleryModelTests output with scenario expectations.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

/// <summary>
/// 验证 GalleryServiceNumber 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for GalleryServiceNumber.</para>
/// </summary>
[TestClass]
public sealed class GalleryServiceNumberTests
{
    /// <summary>
    /// 检查 GalleryServiceNumber 场景结束时 <c>GalleryServiceNumber.TryGetCount(action, maximum + 1, out _)</c> 为假。
    /// <para>Checks that Integer Boundaries Match Both Service Contracts. The final condition <c>GalleryServiceNumber.TryGetCount(action, maximum + 1, out _)</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void IntegerBoundariesMatchBothServiceContracts()
    {
        foreach (var (action, minimum, maximum) in new[] { ("WriteOptions", 1, 3600), ("SqliteBenchmark", 100, 200000) })
        {
            Assert.AreEqual((minimum, maximum), GalleryServiceNumber.Bounds(action));
            foreach (int value in new[] { minimum, minimum + 1, maximum })
            {
                Assert.IsTrue(GalleryServiceNumber.TryGetCount(action, value, out int count));
                Assert.AreEqual(value, count);
            }
            Assert.IsFalse(GalleryServiceNumber.TryGetCount(action, minimum - 1, out _));
            Assert.IsFalse(GalleryServiceNumber.TryGetCount(action, maximum + 1, out _));
        }
    }
    /// <summary>
    /// 检查 GalleryServiceNumber 场景结束时 <c>GalleryServiceNumber.TryRead(action, text, CultureInfo.InvariantCulture, out _), text</c> 为假。
    /// <para>Checks that Fraction Empty Non Numeric And Non Finite Cannot Become An Execution Count. The final condition <c>GalleryServiceNumber.TryRead(action, text, CultureInfo.InvariantCulture, out _), text</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void FractionEmptyNonNumericAndNonFiniteCannotBecomeAnExecutionCount()
    {
        foreach (string action in new[] { "WriteOptions", "SqliteBenchmark" })
        {
            foreach (double value in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, 150.25, double.MaxValue, double.MinValue })
            {
                Assert.IsFalse(GalleryServiceNumber.TryGetCount(action, value, out int count));
                Assert.AreEqual(0, count);
            }
            foreach (string text in new[] { "", " ", "not-a-number", "NaN", "Infinity", "150.25", "200001", "1e999" })
                Assert.IsFalse(GalleryServiceNumber.TryRead(action, text, CultureInfo.InvariantCulture, out _), text);
        }
    }
    /// <summary>
    /// 在 GalleryServiceNumber 场景下核对 <c>rows</c>，期望结果为 <c>5000</c>。
    /// <para>Checks that Localized Text Produces The Same Integer Used In Code And Execution by comparing <c>rows</c> with <c>5000</c>.</para>
    /// </summary>
    [TestMethod]
    public void LocalizedTextProducesTheSameIntegerUsedInCodeAndExecution()
    {
        var french = CultureInfo.GetCultureInfo("fr-FR");
        Assert.IsFalse(GalleryServiceNumber.TryRead("WriteOptions", "47,3", french, out _));
        Assert.IsTrue(GalleryServiceNumber.TryRead("WriteOptions", "53,0", french, out int interval));
        Assert.AreEqual("53", interval.ToString(CultureInfo.InvariantCulture));
        Assert.IsTrue(GalleryServiceNumber.TryRead("SqliteBenchmark", "5,000", CultureInfo.GetCultureInfo("en-US"), out int rows));
        Assert.AreEqual(5000, rows);
    }
    /// <summary>
    /// 在 GalleryServiceNumber 场景下核对 <c>count</c>，期望结果为 <c>151</c>。
    /// <para>Checks that Correcting An Invalid Value Recovers Without Changing The Range by comparing <c>count</c> with <c>151</c>.</para>
    /// </summary>
    [TestMethod]
    public void CorrectingAnInvalidValueRecoversWithoutChangingTheRange()
    {
        foreach (string action in new[] { "WriteOptions", "SqliteBenchmark" })
        {
            Assert.IsFalse(GalleryServiceNumber.TryRead(action, "", CultureInfo.InvariantCulture, out _));
            Assert.IsTrue(GalleryServiceNumber.TryRead(action, "150", CultureInfo.InvariantCulture, out int count));
            Assert.AreEqual(150, count);
            Assert.IsFalse(GalleryServiceNumber.TryRead(action, "150.5", CultureInfo.InvariantCulture, out _));
            Assert.IsTrue(GalleryServiceNumber.TryRead(action, "151", CultureInfo.InvariantCulture, out count));
            Assert.AreEqual(151, count);
        }
    }
    /// <summary>
    /// 检查 GalleryServiceNumber 场景结束时 <c>GalleryServiceNumber.TryGetCount(action, 150, out _)</c> 为假。
    /// <para>Checks that Actions Without Integer Input Are Not Affected By Old Invalid Text. The final condition <c>GalleryServiceNumber.TryGetCount(action, 150, out _)</c> must be false.</para>
    /// </summary>
    [TestMethod]
    public void ActionsWithoutIntegerInputAreNotAffectedByOldInvalidText()
    {
        foreach (string action in GalleryServiceActions.For("dialogs").Concat(GalleryServiceActions.For("configuration")).Concat(GalleryServiceActions.For("sqlite")))
        {
            if (action is "WriteOptions" or "SqliteBenchmark") Assert.IsTrue(GalleryServiceNumber.IsRequired(action));
            else
            {
                Assert.IsFalse(GalleryServiceNumber.IsRequired(action));
                Assert.IsFalse(GalleryServiceNumber.TryGetCount(action, 150, out _));
            }
        }
    }
}
