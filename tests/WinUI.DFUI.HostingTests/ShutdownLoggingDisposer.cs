// ============================================================================
// 文件名称 / File Name   : ShutdownLoggingDisposer.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 HostingTests.cs 拆分 / Extracted from HostingTests.cs
// 功能说明 / Description : 为 HostingTests 提供 Dispose, InvalidOperationException 操作，调用范围由 ShutdownLoggingDisposer 限定。
//                          Provides Dispose, InvalidOperationException operations for HostingTests through ShutdownLoggingDisposer.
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

sealed class ShutdownLoggingDisposer : IDisposable
{
    /// <summary>
    /// 记录 ShutdownLoggingDisposer 场景中的 ErrorMessage，用于核对预期和实际行为。
    /// <para>Captures error message for comparing expected and observed behavior in ShutdownLoggingDisposer.</para>
    /// </summary>
    public const string ErrorMessage = "DFUI shutdown logging disposer fixture";
    /// <summary>
    /// 记录 ShutdownLoggingDisposer 场景中的 DisposeCalls，用于核对预期和实际行为。
    /// <para>Captures dispose calls for comparing expected and observed behavior in ShutdownLoggingDisposer.</para>
    /// </summary>
    public int DisposeCalls { get; private set; }

    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">当前状态无法完成 Dispose 所要求的操作。 / The current state prevents completion of dispose.</exception>
    public void Dispose()
    {
        DisposeCalls++;
        throw new InvalidOperationException(ErrorMessage);
    }
}
