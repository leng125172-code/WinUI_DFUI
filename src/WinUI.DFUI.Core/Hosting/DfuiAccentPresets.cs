// ============================================================================
// 文件名称 / File Name   : DfuiAccentPresets.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiHostOptions.cs 拆分 / Extracted from DfuiHostOptions.cs
// 功能说明 / Description : 将 SignalYellow, SafetyOrange, ProtocolCyan, PrecisionGreen 等关联数据传给 DfuiHostOptions，保持同一份上下文。
//                          Groups SignalYellow, SafetyOrange, ProtocolCyan, PrecisionGreen in a single DfuiAccentPresets context for DfuiHostOptions.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 HostOptions 的数据边界。
//                          Coordinates data exchanged with HostOptions in Hosting.
// 关键约束 / Constraints : 按作用域持有依赖，退出时等待所属任务结束。
//                          Keep dependencies within their scope and drain owned work on shutdown.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Windows.UI;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Hosting;

/// <summary>
/// 在 HostOptions 中隔离 DfuiAccentPresets 的宿主服务与生命周期。
/// <para>Built-in industrial accent color presets for quick global theming.</para>
/// </summary>
public static class DfuiAccentPresets
{
    /// <summary>
    /// 由当前实例的 <c>Color.FromArgb(255, 255, 240, 68)</c> 计算，读取时以 DfuiAccentPresets 的状态为准。
    /// <para>Derived from <c>Color.FromArgb(255, 255, 240, 68)</c> in the current DfuiAccentPresets context.</para>
    /// </summary>
    public static Color SignalYellow => Color.FromArgb(255, 255, 240, 68);
    /// <summary>
    /// 由当前实例的 <c>Color.FromArgb(255, 255, 138, 28)</c> 计算，读取时以 DfuiAccentPresets 的状态为准。
    /// <para>Derived from <c>Color.FromArgb(255, 255, 138, 28)</c> in the current DfuiAccentPresets context.</para>
    /// </summary>
    public static Color SafetyOrange => Color.FromArgb(255, 255, 138, 28);
    /// <summary>
    /// 由当前实例的 <c>Color.FromArgb(255, 0, 217, 245)</c> 计算，读取时以 DfuiAccentPresets 的状态为准。
    /// <para>Derived from <c>Color.FromArgb(255, 0, 217, 245)</c> in the current DfuiAccentPresets context.</para>
    /// </summary>
    public static Color ProtocolCyan => Color.FromArgb(255, 0, 217, 245);
    /// <summary>
    /// 由当前实例的 <c>Color.FromArgb(255, 34, 211, 122)</c> 计算，读取时以 DfuiAccentPresets 的状态为准。
    /// <para>Derived from <c>Color.FromArgb(255, 34, 211, 122)</c> in the current DfuiAccentPresets context.</para>
    /// </summary>
    public static Color PrecisionGreen => Color.FromArgb(255, 34, 211, 122);
    /// <summary>
    /// 由当前实例的 <c>Color.FromArgb(255, 76, 141, 255)</c> 计算，读取时以 DfuiAccentPresets 的状态为准。
    /// <para>Derived from <c>Color.FromArgb(255, 76, 141, 255)</c> in the current DfuiAccentPresets context.</para>
    /// </summary>
    public static Color CobaltBlue => Color.FromArgb(255, 76, 141, 255);
}
