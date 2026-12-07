using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Gallery.Samples.Parameters;
using WinUI.DFUI.Parameters;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.HostingTests;

[TestClass]
public sealed class ParameterAdapterLocalizationTests
{
    private static Dictionary<string,string> Labels(string language)
    {
        using var stream = typeof(ParameterAdapterLocalizationTests).Assembly.GetManifestResourceStream("Dfui.LabLabels." + language + ".resw")!;
        return XElement.Load(stream).Elements("data").ToDictionary(e => (string)e.Attribute("name")!, e => e.Element("value")!.Value);
    }
    private static DfuiParameterWriteRequest Write(long revision = 1) => new("SIM-LINE-A", revision, Guid.NewGuid(), "ENG",
        new Dictionary<string,DfuiParameterValue> { ["cycle.interval"] = DfuiParameterValue.Number(40) });

    [TestMethod]
    public async Task SimulatedSchemaAndChoiceLabelsUseTheRequestedLanguageWithoutChangingValues()
    {
        foreach (string locale in new[] { "en-US", "zh-CN" })
        {
            var text = Labels(locale); var auth = new Access(); var adapter = new DemoParameterAdapter(auth, auth, k => text[k]);
            var snapshot = await adapter.ReadAsync("SIM-LINE-A", default);
            var definitions = snapshot.Definitions.ToDictionary(d => d.Key);
            foreach (var (key, label) in new[] { ("cycle.interval", "Cycle"), ("pressure.target", "Pressure"), ("run.mode", "Mode"), ("inspection.enabled", "Inspection"), ("serial.number", "Serial") })
                Assert.AreEqual(text["LabParameter" + label], definitions[key].Label);
            CollectionAssert.AreEqual(new[] { text["LabParameterManual"], text["LabParameterAuto"] }, definitions["run.mode"].Options.Select(o => o.Label).ToArray());
            Assert.AreEqual(text["LabParameterReadOnly"], definitions["serial.number"].ReadOnlyReason);
            Assert.AreEqual(30m, snapshot.Values["cycle.interval"].NumericValue); Assert.AreEqual("manual", snapshot.Values["run.mode"].TextValue);
            Assert.AreEqual(1, snapshot.Revision);
        }
    }

    [TestMethod]
    public async Task PermissionConflictAndLostConfirmationRetainTheirLocalizedMeaning()
    {
        foreach (string locale in new[] { "en-US", "zh-CN" })
        {
            var text = Labels(locale); var auth = new Access(); var adapter = new DemoParameterAdapter(auth, auth, k => text[k]);
            auth.Allowed = false;
            var denied = await adapter.WriteAsync(Write(), default);
            Assert.AreEqual(DfuiParameterWriteStatus.Rejected, denied.Status); Assert.AreEqual(text["LabParameterNoPermission"], denied.Message);
            auth.Allowed = true;
            var conflict = await adapter.WriteAsync(Write(2), default);
            Assert.AreEqual(DfuiParameterWriteStatus.Conflict, conflict.Status); Assert.AreEqual(text["LabParameterConflict"], conflict.Message);
            adapter.LoseNextConfirmation = true;
            var exception = await Assert.ThrowsExactlyAsync<IOException>(() => adapter.WriteAsync(Write(), default));
            Assert.AreEqual(text["LabParameterConfirmationLost"], exception.Message);
            var actual = await adapter.ReadAsync("SIM-LINE-A", default);
            Assert.AreEqual(2, actual.Revision); Assert.AreEqual(40m, actual.Values["cycle.interval"].NumericValue);
        }
    }

    private sealed class Access : IDfuiAuthService, IDfuiAuthorizationService
    {
        public bool Allowed { get; set; } = true;
        public DfuiUserSession? CurrentSession => new("ENG", "Engineer", DfuiRole.Engineer, "Test", DateTimeOffset.UtcNow);
        public bool IsAuthenticated => true;
        public bool IsLocked => false;
        public bool HasRole(DfuiRole role) => Allowed && role <= DfuiRole.Engineer;
        public bool IsAuthorized(DfuiRole role = DfuiRole.None, string? permission = null) => permission == "Parameters.Write" && HasRole(role);
        public event EventHandler<DfuiUserSession?>? SessionChanged { add { } remove { } }
        public event EventHandler<bool>? LockStateChanged { add { } remove { } }
        public Task<DfuiLoginResult> SignInAsync(DfuiLoginRequest request, CancellationToken token = default) => throw new NotSupportedException();
        public void Lock() => Allowed = false;
        public void SignOut() => Allowed = false;
    }
}
