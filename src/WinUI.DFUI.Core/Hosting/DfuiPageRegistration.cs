// ============================================================================
// 文件名称 / File Name   : DfuiPageRegistration.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiHostExtensions.cs 拆分 / Extracted from DfuiHostExtensions.cs
// 功能说明 / Description : 将 Key, PageType, ViewModelType 等关联数据传给 DfuiHostExtensions，保持同一份上下文。
//                          Groups Key, PageType, ViewModelType in a single DfuiPageRegistration context for DfuiHostExtensions.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 HostExtensions 的数据边界。
//                          Coordinates data exchanged with HostExtensions in Hosting.
// 关键约束 / Constraints : 显示文本随区域变化，不用作持久化键。
//                          Do not persist localized labels as keys.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Reflection;
using Microsoft.UI.Xaml;
using WinUI.DFUI.Localization;
using WinUI.DFUI.Storage;
using WinUI.DFUI.Security;
using WinUI.DFUI.Messaging;
using WinUI.DFUI.Dialogs;
using WinUI.DFUI.Shortcuts;

namespace WinUI.DFUI.Hosting;

internal sealed record DfuiPageRegistration(string Key, Type PageType, Type? ViewModelType = null);
