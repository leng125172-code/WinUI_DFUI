using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Demo;

namespace WinUI.DFUI.GalleryModelTests;

[TestClass]
public sealed class DemoBackdropPolicyTests
{
    [TestMethod]
    public void Windows10MicaRequestUsesAcrylicWhenAvailable()
    {
        Assert.AreEqual(DemoBackdropMode.Acrylic,
            DemoBackdropPolicy.Resolve(DemoBackdropMode.Mica, windows11: false,
                micaSupported: true, acrylicSupported: true, highContrast: false));
    }

    [TestMethod]
    public void Windows11MicaRequestKeepsMicaWhenAvailable()
    {
        Assert.AreEqual(DemoBackdropMode.Mica,
            DemoBackdropPolicy.Resolve(DemoBackdropMode.Mica, windows11: true,
                micaSupported: true, acrylicSupported: true, highContrast: false));
    }

    [TestMethod]
    public void MissingSystemMaterialsAndHighContrastUseDefault()
    {
        Assert.AreEqual(DemoBackdropMode.Default,
            DemoBackdropPolicy.Resolve(DemoBackdropMode.Mica, false, false, false, false));
        Assert.AreEqual(DemoBackdropMode.Default,
            DemoBackdropPolicy.Resolve(DemoBackdropMode.Mica, true, true, true, true));
    }
}
