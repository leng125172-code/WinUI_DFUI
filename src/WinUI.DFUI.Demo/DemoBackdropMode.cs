// ============================================================================
// 文件名称 / File Name   : DemoBackdropMode.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-14
// 修改记录 / History     : 2026-12-14 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DemoBackdropPolicy.cs 拆分 / Extracted from DemoBackdropPolicy.cs
// 功能说明 / Description : 区分 DemoBackdropPolicy 中的 Default, Mica, Acrylic 等取值，供调用方选择处理分支。
//                          Distinguishes Default, Mica, Acrylic in DemoBackdropPolicy for callers handling each case.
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

internal enum DemoBackdropMode {
    /// <summary>沿用组件的默认策略。 / Retain the component default.</summary>
    Default,
    /// <summary>请求系统云母材质，不支持时按窗口策略降级。 / Request Mica with fallback governed by window policy.</summary>
    Mica,
    /// <summary>采用亚克力材质，呈现效果受系统透明设置影响。 / Use acrylic subject to system transparency settings.</summary>
    Acrylic }
