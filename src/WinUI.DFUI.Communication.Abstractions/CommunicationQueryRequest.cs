// ============================================================================
// 文件名称 / File Name   : CommunicationQueryRequest.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication.Abstractions
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-27
// 修改记录 / History     : 2026-12-27 Codex 初始创建 / Initial creation
// 功能说明 / Description : 标识一次按需读取的设备状态查询。
//                          Identify one on-demand device status query.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex / GPT-6
// 生成时间 / Generated   : 2026-12-27
// 核心职责 / Core Duty   : 标识一次按需读取的设备状态查询。
//                          Identify one on-demand device status query.
// 关键约束 / Constraints : 只接受短操作名，不承载原始报文或参数。
//                          Accept short operation names without frames or arguments.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================

namespace WinUI.DFUI.Communication.Abstractions;

/// <summary>
/// 一次只读查询。驱动必须把名称映射到已核准的无副作用操作。
/// <para>One read-only query. Drivers must map its name to an approved operation without side effects.</para>
/// </summary>
public sealed class CommunicationQueryRequest
{
    /// <summary>
    /// 为当前连接创建独立的响应关联标识。
    /// <para>Create a distinct correlation object for the current connection.</para>
    /// </summary>
    /// <param name="session">本次查询绑定的连接。 / Connection bound to this query.</param>
    /// <param name="name">区分大小写的操作名。 / Case-sensitive operation name.</param>
    /// <exception cref="ArgumentNullException">缺少会话。 / A session is required.</exception>
    /// <exception cref="ArgumentException">操作名超长或含非法字符。 / The operation name is invalid or too long.</exception>
    public CommunicationQueryRequest(CommunicationSessionId session, string name)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!IsValidName(name)) throw new ArgumentException("Invalid query name.", nameof(name));
        Session = session;
        Name = name;
    }

    /// <summary>
    /// 操作名由 1 至 64 个 ASCII 字母、数字、短横线或下划线组成。
    /// <para>Names contain 1 to 64 ASCII letters, digits, hyphens or underscores.</para>
    /// </summary>
    /// <param name="name">待检查的操作名。 / Candidate operation name.</param>
    /// <returns>仅检查格式，驱动仍需核对实际操作。 / Checks syntax only. Drivers must verify the operation.</returns>
    public static bool IsValidName(string? name)
        => name is { Length: >= 1 and <= 64 } && name.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    /// <summary>
    /// 连接重建后，旧会话的请求失效。
    /// <para>Requests expire when the connection is replaced.</para>
    /// </summary>
    public CommunicationSessionId Session { get; }

    /// <summary>
    /// 驱动查表用的操作名，禁止直接拼入设备报文。
    /// <para>Driver lookup key. Never interpolate it into a device frame.</para>
    /// </summary>
    public string Name { get; }
}
