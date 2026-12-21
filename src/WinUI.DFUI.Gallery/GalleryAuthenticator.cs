// ============================================================================
// 文件名称 / File Name   : GalleryAuthenticator.cs
// 项目/模块 / Module      : WinUI.DFUI.Gallery
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-04
// 修改记录 / History     : 2026-12-04 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 GallerySession.cs 拆分 / Extracted from GallerySession.cs
// 功能说明 / Description : 为 GallerySession 提供 AuthenticateAsync 操作，调用范围由 GalleryAuthenticator 限定。
//                          Provides AuthenticateAsync operations for GallerySession through GalleryAuthenticator.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-04
// 核心职责 / Core Duty   : 将演示数据及交互结果映射到 GallerySession。
//                          Map view data and interaction results to GallerySession.
// 关键约束 / Constraints : 连接代次变化后不得沿用旧会话的在途结果。
//                          Discard stale completions after a connection generation changes.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Globalization;
using System.Xml.Linq;
using Microsoft.Windows.Globalization;
using WinUI.DFUI.Hosting;
using WinUI.DFUI.Security;

namespace WinUI.DFUI.Gallery;

// Deliberately isolated sample identities. Browsing the Gallery does not create a session.
/// <summary>
/// 在 GallerySession 中隔离 GalleryAuthenticator 的会话所有权。
/// <para>Isolates session ownership for GalleryAuthenticator within GallerySession.</para>
/// </summary>
public sealed class GalleryAuthenticator : IDfuiAuthenticator
{
    /// <summary>
    /// 根据本次身份验证输入判断会话能否建立，不得在诊断中记录凭据。
    /// <para>Evaluates sign-in for the current attempt without logging credentials.</para>
    /// </summary>
    /// <param name="request">本次调用的请求数据及上下文。 / Request data and context for this invocation.</param>
    /// <param name="cancellationToken">传播取消请求，不代表底层工作已结束。省略时为 <c>default</c>。 / Requests cancellation without certifying completion. Defaults to <c>default</c>.</param>
    /// <returns>异步完成后提供 AuthenticateAsync 的处理结果。 / Await for the result of authenticate.</returns>
    public Task<DfuiLoginResult> AuthenticateAsync(DfuiLoginRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        DfuiRole? role = request.Identifier switch
        { "gallery-operator" => DfuiRole.Operator, "gallery-engineer" => DfuiRole.Engineer, "gallery-admin" => DfuiRole.Administrator, _ => null };
        return Task.FromResult(request.Kind == DfuiLoginKind.Password && request.SecretOrCode == "gallery" && role is { } value
            ? DfuiLoginResult.Success(new DfuiUserSession(request.Identifier, value.ToString(), value, "Gallery", DateTimeOffset.Now))
            : DfuiLoginResult.Failure("Gallery: gallery-operator / gallery-engineer / gallery-admin; gallery"));
    }
}
