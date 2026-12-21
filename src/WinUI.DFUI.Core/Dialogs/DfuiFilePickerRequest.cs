// ============================================================================
// 文件名称 / File Name   : DfuiFilePickerRequest.cs
// 项目/模块 / Module      : WinUI.DFUI.Dialogs
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiWindowInteractions.cs 拆分 / Extracted from DfuiWindowInteractions.cs
// 功能说明 / Description : 为 DfuiWindowInteractions 提供 Capture, ArgumentException, new 操作，调用范围由 DfuiFilePickerRequest 限定。
//                          Provides Capture, ArgumentException, new operations for DfuiWindowInteractions through DfuiFilePickerRequest.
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
/// 在 WindowInteractions 中隔离 DfuiFilePickerRequest 的窗口作用域与生命周期。
/// <para>Isolates window scope and lifetime for DfuiFilePickerRequest within WindowInteractions.</para>
/// </summary>
public sealed class DfuiFilePickerRequest
{
    /// <summary>
    /// 供 DfuiFilePickerRequest 处理窗口作用域与生命周期时使用的 Kind，按 DfuiFilePickerKind 契约传递。
    /// <para>Carries kind as DfuiFilePickerKind for window scope and lifetime in DfuiFilePickerRequest.</para>
    /// </summary>
    public DfuiFilePickerKind Kind { get; init; }
    /// <summary>
    /// 供 DfuiFilePickerRequest 处理窗口作用域与生命周期时使用的 Extensions，按 IReadOnlyList&lt;string&gt; 契约传递。
    /// <para>Carries extensions as IReadOnlyList&lt;string&gt; for window scope and lifetime in DfuiFilePickerRequest.</para>
    /// </summary>
    public IReadOnlyList<string> Extensions { get; init; } = ["*"];
    /// <summary>
    /// 供 DfuiFilePickerRequest 在处理 Allow Multiple 条件时选择分支，状态变化后需重新判断。
    /// <para>Branch condition for allow multiple in DfuiFilePickerRequest. Re-evaluate after a state change.</para>
    /// </summary>
    public bool AllowMultiple { get; init; }
    /// <summary>
    /// 供 DfuiFilePickerRequest 呈现 Suggested File Name，不作为持久化标识。
    /// <para>Presentation text for DfuiFilePickerRequest suggested file name. Do not use it as a persisted key.</para>
    /// </summary>
    public string SuggestedFileName { get; init; } = "";
    /// <summary>
    /// 供 DfuiFilePickerRequest 呈现 File Type Description，不作为持久化标识。
    /// <para>Presentation text for DfuiFilePickerRequest file type description. Do not use it as a persisted key.</para>
    /// </summary>
    public string FileTypeDescription { get; init; } = "";
    /// <summary>
    /// 供 DfuiFilePickerRequest 呈现 Commit Button Text，不作为持久化标识。
    /// <para>Presentation text for DfuiFilePickerRequest commit button text. Do not use it as a persisted key.</para>
    /// </summary>
    public string CommitButtonText { get; init; } = "";

    internal DfuiFilePickerRequest Capture()
    {
        ArgumentNullException.ThrowIfNull(Extensions);
        var extensions = Extensions.ToArray();
        if (!Enum.IsDefined(Kind) || extensions.Length is < 1 or > 32 ||
            extensions.Distinct(StringComparer.OrdinalIgnoreCase).Count() != extensions.Length ||
            extensions.Any(extension => !ValidExtension(extension)) ||
            Kind is DfuiFilePickerKind.SaveFile or DfuiFilePickerKind.SaveFilePath && extensions.Contains("*") ||
            Kind != DfuiFilePickerKind.OpenFile && AllowMultiple ||
            SuggestedFileName is null || FileTypeDescription is null || CommitButtonText is null ||
            SuggestedFileName.Length > 240 || SuggestedFileName.Any(character => char.IsControl(character) || "\\/:*?\"<>|".Contains(character)))
            throw new ArgumentException("The file picker request is invalid.");
        return new() { Kind = Kind, Extensions = Array.AsReadOnly(extensions), AllowMultiple = AllowMultiple,
            SuggestedFileName = SuggestedFileName, FileTypeDescription = FileTypeDescription, CommitButtonText = CommitButtonText };
    }

    private static bool ValidExtension(string? extension) => extension == "*" || extension is { Length: > 1 and <= 32 }
        && extension[0] == '.' && extension[^1] != '.'
        && extension.Skip(1).All(character => char.IsLetterOrDigit(character) || character is '.' or '_' or '-');
}
