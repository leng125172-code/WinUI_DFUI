// ============================================================================
// 文件名称 / File Name   : GallerySampleOptions.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Models
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 在 Models 中组织 GallerySampleOptions 的界面状态和数据绑定。
//                          Coordinates view state and data binding for GallerySampleOptions in Models.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GallerySampleOptions。
//                          Map view data and interaction results to GallerySampleOptions.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Gallery.Models;

/// <summary>
/// 在 Models 中组织 GallerySampleOptions 的界面状态和数据绑定。
/// <para>Gallery-owned preference section; never changes the framework or Demo settings.</para>
/// </summary>
public sealed class GallerySampleOptions
{
    /// <summary>
    /// 供 GallerySampleOptions 处理组件调用与数据传递时使用的 Interval，按 int 契约传递。
    /// <para>Carries interval as int for component calls and data flow in GallerySampleOptions.</para>
    /// </summary>
    public int Interval { get; set; } = 30;
}
