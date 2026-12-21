// ============================================================================
// 文件名称 / File Name   : WritableGateway.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 HostingTests.cs 拆分 / Extracted from HostingTests.cs
// 功能说明 / Description : 将 Host, Port, Counter 等关联数据传给 HostingTests，保持同一份上下文。
//                          Groups Host, Port, Counter in a single WritableGateway context for HostingTests.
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

sealed class WritableGateway
{
    /// <summary>
    /// 记录 WritableGateway 场景中的 Host，用于核对预期和实际行为。
    /// <para>Captures host for comparing expected and observed behavior in WritableGateway.</para>
    /// </summary>
    public string Host { get; set; } = "";
    /// <summary>
    /// 传输端口，解释方式由当前连接配置决定。
    /// <para>Transport port interpreted within the connection profile.</para>
    /// </summary>
    public int Port { get; set; }
    /// <summary>
    /// 供 WritableGateway 核对 Counter 的当前观测值，并发更新后应重新读取。
    /// <para>Observed counter in WritableGateway. Read again after concurrent updates.</para>
    /// </summary>
    public int Counter { get; set; }
}
