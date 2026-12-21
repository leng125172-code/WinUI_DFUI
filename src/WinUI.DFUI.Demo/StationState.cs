// ============================================================================
// 文件名称 / File Name   : StationState.cs
// 项目/模块 / Module      : WinUI.DFUI.Demo
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 LineCatalog.cs 拆分 / Extracted from LineCatalog.cs
// 功能说明 / Description : 区分 LineCatalog 中的 Offline, Running, Attention, Fault 等取值，供调用方选择处理分支。
//                          Distinguishes Offline, Running, Attention, Fault in LineCatalog for callers handling each case.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 LineCatalog。
//                          Map view data and interaction results to LineCatalog.
// 关键约束 / Constraints : 诊断信息不得包含凭据或未脱敏的设备数据。
//                          Keep credentials and unredacted device data out of diagnostics.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Text.Json;
using Microsoft.Extensions.Options;
using Microsoft.Windows.Globalization;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Demo.Localization;
using System.Globalization;

namespace WinUI.DFUI.Demo;

/// <summary>
/// 在 Demo 中组织 LineCatalog 的日志记录与显示。
/// <para>Coordinates log capture and display for LineCatalog in Demo.</para>
/// </summary>
public enum StationState {
    /// <summary>当前连接不可用，旧读数不能作为在线依据。 / Offline. Prior readings do not establish connectivity.</summary>
    Offline,
    /// <summary>执行已开始，释放资源前仍须等待结束。 / Work has started. Await completion before release.</summary>
    Running,
    /// <summary>提示操作员核查当前状态。 / Indicates a condition requiring attention.</summary>
    Attention,
    /// <summary>处理未成功，需保留故障信息。 / Processing failed. Preserve failure evidence.</summary>
    Fault,
    /// <summary>当前没有活动操作。 / No operation is active.</summary>
    Idle }
