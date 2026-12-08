using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.CommunicationTests;

[TestClass]
public sealed class CommunicationSampleTests
{
    private static readonly DateTimeOffset Received = new(2026, 12, 8, 0, 0, 0, TimeSpan.Zero);
    private static CommunicationSessionId Session() => new("PLC-甲", 1, Guid.NewGuid());

    [TestMethod]
    public void IndependentHostsCannotAliasConnectionIdentityWithTheSameGeneration()
    {
        var first = Session(); var second = Session();
        Assert.AreNotEqual(first, second);
        Assert.AreEqual(first, new CommunicationSessionId(first.DeviceId, first.Generation, first.ConnectionId));
    }

    [TestMethod]
    public void SessionCannotRepresentAnUninitializedConnection()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationSessionId("PLC", 0, Guid.NewGuid()));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationSessionId("PLC", 1, Guid.Empty));
        Assert.ThrowsExactly<ArgumentException>(() => new CommunicationSessionId(" PLC", 1, Guid.NewGuid()));
    }

    [TestMethod]
    public void BinarySnapshotDoesNotChangeWhenProducerOrConsumerMutatesItsArray()
    {
        byte[] source = [1, 2, 3];
        var value = CommunicationValue.FromBytes(source);
        source[0] = 9;
        var exposed = (byte[])value.ToObject(); exposed[1] = 9;
        CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, (byte[])value.ToObject());
    }

    [TestMethod]
    public void UnknownReadingRemainsNullInsteadOfInventingZero()
    {
        var sample = new CommunicationSample(Session(), "temperature", 0, CommunicationQuality.Bad, null, Received);
        Assert.IsNull(sample.Value);
        Assert.IsFalse(sample.IsFreshAt(Received, TimeSpan.FromSeconds(1)));
    }

    [TestMethod]
    public void GoodReadingWithoutAValueIsRejected()
        => Assert.ThrowsExactly<ArgumentException>(() => new CommunicationSample(Session(), "p", 1, CommunicationQuality.Good, null, Received));

    [TestMethod]
    public void StaleReadingCanRetainItsLastValueWithoutBecomingFresh()
    {
        var sample = new CommunicationSample(Session(), "p", 2, CommunicationQuality.Stale, CommunicationValue.FromInt64(42), Received);
        Assert.AreEqual(42L, sample.Value!.ToObject());
        Assert.IsFalse(sample.IsFreshAt(Received, TimeSpan.FromDays(1)));
    }

    [TestMethod]
    public void FreshnessUsesReceptionTimeEvenWhenSourceClockIsAhead()
    {
        var sample = new CommunicationSample(Session(), "p", 1, CommunicationQuality.Good, CommunicationValue.FromBoolean(true), Received, Received.AddDays(1));
        Assert.IsTrue(sample.IsFreshAt(Received.AddSeconds(1), TimeSpan.FromSeconds(1)));
        Assert.IsFalse(sample.IsFreshAt(Received.AddSeconds(2), TimeSpan.FromSeconds(1)));
        Assert.IsFalse(sample.IsFreshAt(Received.AddSeconds(-1), TimeSpan.FromSeconds(1)));
    }

    [TestMethod]
    public void InvalidSequenceQualityAndExpiryCannotMasqueradeAsAReading()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationSample(Session(), "p", -1, CommunicationQuality.Bad, null, Received));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CommunicationSample(Session(), "p", 0, (CommunicationQuality)999, null, Received));
        var sample = new CommunicationSample(Session(), "p", 0, CommunicationQuality.Bad, null, Received);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => sample.IsFreshAt(Received, TimeSpan.Zero));
    }

    [TestMethod]
    public void NonFiniteNumbersAreNotGoodMeasurementValues()
    {
        foreach (var value in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => CommunicationValue.FromFloat64(value));
    }

    [TestMethod]
    public void NumericIdentityAndPrecisionArePreserved()
    {
        Assert.AreEqual(ulong.MaxValue, CommunicationValue.FromUInt64(ulong.MaxValue).ToObject());
        Assert.AreEqual(long.MinValue, CommunicationValue.FromInt64(long.MinValue).ToObject());
        Assert.AreEqual(0.1234567890123456789012345678m, CommunicationValue.FromDecimal(0.1234567890123456789012345678m).ToObject());
        Assert.AreEqual(CommunicationValueKind.Float64, CommunicationValue.FromFloat64(1.25).Kind);
    }

    [TestMethod]
    public void NullTextDoesNotBecomeAnEmptyOrNumericValue()
        => Assert.ThrowsExactly<ArgumentNullException>(() => CommunicationValue.FromText(null!));

    [TestMethod]
    public void ContractAssemblyDoesNotLoadVendorOrDesktopFrameworkDependencies()
    {
        var dependencies = typeof(CommunicationSample).Assembly.GetReferencedAssemblies();
        var sharedFramework = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        Assert.IsTrue(dependencies.All(name => File.Exists(Path.Combine(sharedFramework, name.Name + ".dll"))),
            string.Join(", ", dependencies.Select(name => name.Name)));
        Assert.IsFalse(dependencies.Any(name => name.Name!.Contains("Windows") || name.Name.Contains("Hsl")));
    }
}
