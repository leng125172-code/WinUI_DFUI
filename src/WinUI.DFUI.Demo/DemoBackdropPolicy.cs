// ============================================================================
// 文件名称 / File Name   : DemoBackdropPolicy.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-14
// 修改记录 / History     : 2026-12-14 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Demo 中组织 DemoBackdropPolicy 的窗口背景材质。
//                          Coordinates window backdrop materials for DemoBackdropPolicy in Demo.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-14
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 DemoBackdropPolicy。
//                          Map view data and interaction results to DemoBackdropPolicy.
// 关键约束 / Constraints : 系统不支持请求的材质时仍需保证内容可读。
//                          Keep content legible when the requested material is unavailable.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Demo;

internal static class DemoBackdropPolicy
{
    internal static DemoBackdropMode Resolve(DemoBackdropMode requested, bool windows11,
        bool micaSupported, bool acrylicSupported, bool highContrast)
    {
        if (requested == DemoBackdropMode.Default || highContrast) return DemoBackdropMode.Default;
        if (requested == DemoBackdropMode.Mica && windows11 && micaSupported) return DemoBackdropMode.Mica;
        return acrylicSupported ? DemoBackdropMode.Acrylic : DemoBackdropMode.Default;
    }
}
