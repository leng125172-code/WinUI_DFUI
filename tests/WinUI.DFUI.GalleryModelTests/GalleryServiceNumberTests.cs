using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Models;

namespace WinUI.DFUI.GalleryModelTests;

[TestClass]
public sealed class GalleryServiceNumberTests
{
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
