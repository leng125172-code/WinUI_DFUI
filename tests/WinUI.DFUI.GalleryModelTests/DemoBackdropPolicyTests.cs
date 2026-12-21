// ============================================================================
// 文件名称 / File Name   : DemoBackdropPolicyTests.cs
// 项目/模块 / Module      : WinUI.DFUI.GalleryModelTests
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-14
// 修改记录 / History     : 2026-12-14 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 验证 DemoBackdropPolicy 的调用顺序和结果边界。
//                          Exercises invocation order and outcome boundaries for DemoBackdropPolicy.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-14
// 核心职责 / Core Duty   : 通过独立用例核对窗口背景材质。
//                          Checks window backdrop materials using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Demo;

namespace WinUI.DFUI.GalleryModelTests;

/// <summary>
/// 验证 DemoBackdropPolicy 的调用顺序和结果边界。
/// <para>Exercises invocation order and outcome boundaries for DemoBackdropPolicy.</para>
/// </summary>
[TestClass]
public sealed class DemoBackdropPolicyTests
{
    /// <summary>
    /// 验证 DemoBackdropPolicyTests 的场景 Windows10MicaRequestUsesAcrylicWhenAvailable，核对触发条件和可观察结果。
    /// <para>Checks that windows10 Mica Request Uses Acrylic When Available.</para>
    /// </summary>
    [TestMethod]
    public void Windows10MicaRequestUsesAcrylicWhenAvailable()
    {
        Assert.AreEqual(DemoBackdropMode.Acrylic,
            DemoBackdropPolicy.Resolve(DemoBackdropMode.Mica, windows11: false,
                micaSupported: true, acrylicSupported: true, highContrast: false));
    }

    /// <summary>
    /// 验证 DemoBackdropPolicyTests 的场景 Windows11MicaRequestKeepsMicaWhenAvailable，核对触发条件和可观察结果。
    /// <para>Checks that windows11 Mica Request Keeps Mica When Available.</para>
    /// </summary>
    [TestMethod]
    public void Windows11MicaRequestKeepsMicaWhenAvailable()
    {
        Assert.AreEqual(DemoBackdropMode.Mica,
            DemoBackdropPolicy.Resolve(DemoBackdropMode.Mica, windows11: true,
                micaSupported: true, acrylicSupported: true, highContrast: false));
    }

    /// <summary>
    /// 验证 DemoBackdropPolicyTests 的场景 MissingSystemMaterialsAndHighContrastUseDefault，核对触发条件和可观察结果。
    /// <para>Checks that missing System Materials And High Contrast Use Default.</para>
    /// </summary>
    [TestMethod]
    public void MissingSystemMaterialsAndHighContrastUseDefault()
    {
        Assert.AreEqual(DemoBackdropMode.Default,
            DemoBackdropPolicy.Resolve(DemoBackdropMode.Mica, false, false, false, false));
        Assert.AreEqual(DemoBackdropMode.Default,
            DemoBackdropPolicy.Resolve(DemoBackdropMode.Mica, true, true, true, true));
    }
}
