// ============================================================================
// 文件名称 / File Name   : IDfuiConfigMigration.cs
// 项目/模块 / Module      : WinUI.DFUI.Storage
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 IDfuiConfigStore.cs 拆分 / Extracted from IDfuiConfigStore.cs
// 功能说明 / Description : 为 IDfuiConfigStore 提供 Apply 操作，调用范围由 IDfuiConfigMigration 限定。
//                          Provides Apply operations for IDfuiConfigStore through IDfuiConfigMigration.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Storage 内协调调用方和 ConfigStore 的数据边界。
//                          Coordinates data exchanged with ConfigStore in Storage.
// 关键约束 / Constraints : 验证配置后再交给使用方，避免暴露半更新的值。
//                          Validate before publication so consumers never see partial updates.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WinUI.DFUI.Hosting;
using Windows.UI;

namespace WinUI.DFUI.Storage;

/// <summary>
/// 在 ConfigStore 中隔离 IDfuiConfigMigration 的配置载入和保存。
/// <para>Upgrades a persisted JSON document by one schema version before binding typed settings.</para>
/// </summary>
public interface IDfuiConfigMigration
{
    /// <summary>
    /// 供 IDfuiConfigMigration 处理配置载入和保存时使用的 FromVersion，按 int 契约传递。
    /// <para>Carries from version as int for configuration handling in IDfuiConfigMigration.</para>
    /// </summary>
    int FromVersion { get; }
    /// <summary>
    /// 为 IDfuiConfigMigration 约定 Apply 的调用边界，依据配置载入和保存的当前状态处理。
    /// <para>Defines the apply operation for configuration handling within IDfuiConfigMigration.</para>
    /// </summary>
    /// <param name="settings">传给 Apply 的 JsonObject 输入。 / JsonObject input to Apply.</param>
    void Apply(JsonObject settings);
}
