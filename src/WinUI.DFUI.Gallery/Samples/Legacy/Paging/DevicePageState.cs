// ============================================================================
// 文件名称 / File Name   : DevicePageState.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Paging
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 PagedDevicesViewModel.cs 拆分 / Extracted from PagedDevicesViewModel.cs
// 功能说明 / Description : 区分 PagedDevicesViewModel 中的 Empty, Busy, Content, Error 等取值，供调用方选择处理分支。
//                          Distinguishes Empty, Busy, Content, Error in PagedDevicesViewModel for callers handling each case.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 PagedDevicesViewModel。
//                          Map view data and interaction results to PagedDevicesViewModel.
// 关键约束 / Constraints : 界面更新遵循窗口线程归属，卸载后不再保留页面订阅。
//                          Update through the owning UI thread and detach page subscriptions on unload.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Paging;

/// <summary>
/// 在 Paging 中组织 PagedDevicesViewModel 的界面状态和数据绑定。
/// <para>Coordinates view state and data binding for PagedDevicesViewModel in Paging.</para>
/// </summary>
public enum DevicePageState {
    /// <summary>当前没有可呈现的内容。 / No content to present.</summary>
    Empty,
    /// <summary>已有操作占用当前执行槽。 / The execution slot is busy.</summary>
    Busy,
    /// <summary>数据可用，显示主内容区。 / Data is available for the main content view.</summary>
    Content,
    /// <summary>处理未成功，需保留故障信息。 / Processing failed. Preserve failure evidence.</summary>
    Error,
    /// <summary>处理被取消，不撤销已经发生的外部影响。 / Cancellation does not undo prior external effects.</summary>
    Canceled }
