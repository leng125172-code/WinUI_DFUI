// ============================================================================
// 文件名称 / File Name   : DfuiFilePickerKind.cs
// 项目/模块 / Module      : WinUI.DFUI.Dialogs
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiWindowInteractions.cs 拆分 / Extracted from DfuiWindowInteractions.cs
// 功能说明 / Description : 处理 WindowInteractions 中的窗口作用域与生命周期。
//                          Handles window scope and lifetime in WindowInteractions.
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
/// 处理 WindowInteractions 中的窗口作用域与生命周期。
/// <para>Handles window scope and lifetime in WindowInteractions.</para>
/// </summary>
public enum DfuiFilePickerKind {
    /// <summary>选择已有文件供读取。 / Select an existing file for input.</summary>
    OpenFile,
    /// <summary>提示用户选择文件保存目标。 / Prompt for the file to save.</summary>
    SaveFile,
    /// <summary>选择目录作为操作目标。 / Select a directory as the operation target.</summary>
    Folder,
    /// <summary>返回保存位置，实际写入由调用方完成。 / Return a destination path and leave writing to the caller.</summary>
    SaveFilePath }
