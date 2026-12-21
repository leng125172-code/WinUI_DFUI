// ============================================================================
// 文件名称 / File Name   : DfuiFilePickerResult.cs
// 项目/模块 / Module      : WinUI.DFUI.Dialogs
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiWindowInteractions.cs 拆分 / Extracted from DfuiWindowInteractions.cs
// 功能说明 / Description : 为 DfuiWindowInteractions 提供 ArgumentException 操作，调用范围由 DfuiFilePickerResult 限定。
//                          Provides ArgumentException operations for DfuiWindowInteractions through DfuiFilePickerResult.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Dialogs 内协调调用方和 WindowInteractions 的数据边界。
//                          Coordinates data exchanged with WindowInteractions in Dialogs.
// 关键约束 / Constraints : 窗口关闭后停止操作其界面对象，避免继续持有订阅。
//                          Stop using UI objects and release subscriptions when the window closes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Logging;

namespace WinUI.DFUI.Dialogs;

/// <summary>
/// 在 WindowInteractions 中隔离 DfuiFilePickerResult 的窗口作用域与生命周期。
/// <para>Isolates window scope and lifetime for DfuiFilePickerResult within WindowInteractions.</para>
/// </summary>
public sealed class DfuiFilePickerResult
{
    /// <summary>
    /// 为 DfuiFilePickerResult 绑定本次使用的依赖与初始条件（status, paths）。
    /// <para>Initializes DfuiFilePickerResult with the supplied status, paths context.</para>
    /// </summary>
    /// <param name="status">用于初始化 Status 的 DfuiDialogStatus 值。 / DfuiDialogStatus value used to initialize Status.</param>
    /// <param name="paths">本次处理使用的 paths 集合，调用期间保持内容稳定。省略时为 <c>null</c>。 / Input sequence for paths. Keep it stable during the call. Defaults to <c>null</c>.</param>
    /// <exception cref="ArgumentException">DfuiFilePickerResult 的输入不符合范围或格式要求。 / Invalid input range or format for DfuiFilePickerResult.</exception>
    public DfuiFilePickerResult(DfuiDialogStatus status, IReadOnlyList<string>? paths = null)
    {
        var captured = paths?.ToArray() ?? [];
        if (!Enum.IsDefined(status) || captured.Any(string.IsNullOrWhiteSpace) ||
            status == DfuiDialogStatus.Accepted && captured.Length == 0 ||
            status != DfuiDialogStatus.Accepted && captured.Length != 0)
            throw new ArgumentException("The file picker result is invalid.");
        Status = status;
        Paths = Array.AsReadOnly(captured);
    }
    /// <summary>
    /// 最近一次观测到的状态，后续操作仍需检查结果。
    /// <para>Most recently observed status, independent of later outcomes.</para>
    /// </summary>
    public DfuiDialogStatus Status { get; }
    /// <summary>
    /// 供 DfuiFilePickerResult 处理窗口作用域与生命周期时使用的 Paths，按 IReadOnlyList&lt;string&gt; 契约传递。
    /// <para>Carries paths as IReadOnlyList&lt;string&gt; for window scope and lifetime in DfuiFilePickerResult.</para>
    /// </summary>
    public IReadOnlyList<string> Paths { get; }
}
