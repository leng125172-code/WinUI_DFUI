// ============================================================================
// 文件名称 / File Name   : TestOperationPolicy.cs
// 项目/模块 / Module      : WinUI.DFUI.HostingTests
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 HostingTests.cs 拆分 / Extracted from HostingTests.cs
// 功能说明 / Description : 为 HostingTests 提供 Allows 操作，调用范围由 TestOperationPolicy 限定。
//                          Provides Allows operations for HostingTests through TestOperationPolicy.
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

sealed class TestOperationPolicy : IDfuiAuthorizationPolicy
{
    /// <summary>
    /// 在 TestOperationPolicy 中核对 Allows 的执行结果，断言仅覆盖本次测试条件。
    /// <para>Checks the allows scenario in TestOperationPolicy within the supplied test conditions.</para>
    /// </summary>
    /// <param name="session">限定本次操作所属的连接或会话。 / Session or connection owning the operation.</param>
    /// <param name="permission">传给 Allows 的 string 输入。 / string input to Allows.</param>
    /// <returns>满足 Allows 判定条件时为真。 / True when the allows condition holds.</returns>
    /// <exception cref="InvalidOperationException">当前状态无法完成 Allows 所要求的操作。 / The current state prevents completion of allows.</exception>
    public bool Allows(DfuiUserSession session, string permission) => permission switch
    {
        "Fixture.Allow" => session.Account == "ENG-02",
        "Fixture.Throw" => throw new InvalidOperationException("Fixture policy unavailable."),
        _ => false
    };
}
