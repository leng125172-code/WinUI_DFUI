// ============================================================================
// 文件名称 / File Name   : SqliteSoakSample.cs
// 项目/模块 / Module      : WinUI.DFUI.Soak
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 SqliteRetentionSoak.cs 拆分 / Extracted from SqliteRetentionSoak.cs
// 功能说明 / Description : 将 Round, PeakPages, SettledPages, FreePages 等关联数据传给 SqliteRetentionSoak，保持同一份上下文。
//                          Groups Round, PeakPages, SettledPages, FreePages in a single SqliteSoakSample context for SqliteRetentionSoak.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 通过独立用例核对SQLite 读写与事务。
//                          Checks SQLite access and transactions using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Storage;

namespace WinUI.DFUI.Soak;

internal sealed record SqliteSoakSample(int Round, long PeakPages, long SettledPages, long FreePages, long PageSize,
    long DatabaseBytes, long WalBytes, long ShmBytes, long ManagedBytes, long PrivateBytes, int Handles, long AuditRows);
