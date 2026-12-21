// ============================================================================
// 文件名称 / File Name   : DeviceSettings.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery.Samples.Legacy.Forms
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DeviceFormViewModel.cs 拆分 / Extracted from DeviceFormViewModel.cs
// 功能说明 / Description : 将 Name, Code, IntervalSeconds 等关联数据传给 DeviceFormViewModel，保持同一份上下文。
//                          Groups Name, Code, IntervalSeconds in a single DeviceSettings context for DeviceFormViewModel.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 DeviceFormViewModel。
//                          Map view data and interaction results to DeviceFormViewModel.
// 关键约束 / Constraints : 草稿不能覆盖尚未确认的业务值。
//                          Keep draft input distinct from accepted values.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinUI.DFUI.Hosting;

namespace WinUI.DFUI.Gallery.Samples.Legacy.Forms;

/// <summary>
/// 将 DeviceFormViewModel 的相关字段作为一组传递，保留同一次调用的上下文。
/// <para>Carries related DeviceFormViewModel fields together for a single invocation.</para>
/// </summary>
/// <param name="Name">本次调用的 Name 输入，按 string 约定处理。 / string input for name in this operation.</param>
/// <param name="Code">本次调用的 Code 输入，按 string 约定处理。 / string input for code in this operation.</param>
/// <param name="IntervalSeconds">相邻两次调度之间的间隔，单位为秒。 / Scheduling interval measured in seconds.</param>
public sealed record DeviceSettings(string Name, string Code, int IntervalSeconds);
