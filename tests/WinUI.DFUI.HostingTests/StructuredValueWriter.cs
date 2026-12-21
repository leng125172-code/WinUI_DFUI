// ============================================================================
// 文件名称 / File Name   : StructuredValueWriter.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 HostingTests.cs 拆分 / Extracted from HostingTests.cs
// 功能说明 / Description : 为 HostingTests 提供 WriteAsync 操作，调用范围由 StructuredValueWriter 限定。
//                          Provides WriteAsync operations for HostingTests through StructuredValueWriter.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 通过独立用例核对宿主服务与生命周期。
//                          Checks host service lifetime using isolated cases.
// 关键约束 / Constraints : 测试结果只覆盖指定输入和平台，不代表设备已通过现场验收。
//                          Results cover only the selected inputs and platform, not field acceptance.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Buffers.Binary;
using System.Diagnostics;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.UI.Dispatching;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WinUI.DFUI.Diagnostics;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;
using WinUI.DFUI.Storage;


namespace WinUI.DFUI.HostingTests;

sealed class StructuredValueWriter : IDfuiBatchWriter<StructuredValue>
{
    /// <summary>
    /// 记录 StructuredValueWriter 场景中的 LargestBatch，用于核对预期和实际行为。
    /// <para>Captures largest batch for comparing expected and observed behavior in StructuredValueWriter.</para>
    /// </summary>
    public int LargestBatch { get; private set; }

    /// <inheritdoc />
    /// <remarks>
    /// 在 StructuredValueWriter 中核对 Write 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the write scenario in StructuredValueWriter within the supplied test conditions.</para>
    /// </remarks>
    public Task WriteAsync(SqliteConnection connection, SqliteTransaction transaction, IReadOnlyList<StructuredValue> records,
        CancellationToken cancellationToken)
    {
        LargestBatch = Math.Max(LargestBatch, records.Count);
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "INSERT INTO structured_values VALUES ($id, $payload, $label);";
        var id = command.Parameters.Add("$id", SqliteType.Integer);
        var payload = command.Parameters.Add("$payload", SqliteType.Text);
        var label = command.Parameters.Add("$label", SqliteType.Text);
        command.Prepare();
        foreach (var record in records)
        {
            cancellationToken.ThrowIfCancellationRequested();
            id.Value = record.Id;
            payload.Value = JsonSerializer.Serialize(record.Values);
            label.Value = record.Label;
            command.ExecuteNonQuery();
        }
        return Task.CompletedTask;
    }
}
