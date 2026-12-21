// ============================================================================
// 文件名称 / File Name   : CommunicationPublishExecution.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-12
// 修改记录 / History     : 2026-12-12 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 CommunicationPublishExecution 中的消息发布与应答。
//                          Handles publication and acknowledgement in CommunicationPublishExecution.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-12
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationPublishExecution 的数据边界。
//                          Coordinates data exchanged with CommunicationPublishExecution in Communication.
// 关键约束 / Constraints : 本地发送完成不表示下游已接收。
//                          A completed local send cannot establish downstream receipt.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
namespace WinUI.DFUI.Communication;

/// <summary>
/// 处理 CommunicationPublishExecution 中的消息发布与应答。
/// <para>Owned publisher scheduling configuration; construction performs no driver IO.</para>
/// </summary>
public sealed class CommunicationPublishExecution
{
    /// <summary>
    /// 为 CommunicationPublishExecution 绑定本次使用的依赖与初始条件（budget, options, kind）。
    /// <para>Initializes CommunicationPublishExecution with the supplied budget, options, kind context.</para>
    /// </summary>
    /// <param name="budget">用于初始化 Budget 的 CommunicationIoBudget 值。不可为空。 / CommunicationIoBudget value used to initialize Budget. Required.</param>
    /// <param name="options">控制本次行为的配置选项。省略时为 <c>null</c>。 / Options governing this operation. Defaults to <c>null</c>.</param>
    /// <param name="kind">用于初始化 Kind 的 CommunicationIoKind 值。省略时为 <c>CommunicationIoKind.SynchronousFallback</c>。 / CommunicationIoKind value used to initialize Kind. Defaults to <c>CommunicationIoKind.SynchronousFallback</c>.</param>
    /// <exception cref="ArgumentNullException">必需参数为空引用。 / A required argument is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">不满足调用要求，触发条件包括 <c>!Enum.IsDefined(kind)</c>。 / Rejected when a guard holds, including <c>!Enum.IsDefined(kind)</c>.</exception>
    public CommunicationPublishExecution(CommunicationIoBudget budget,
        CommunicationPublishQueueOptions? options = null,
        CommunicationIoKind kind = CommunicationIoKind.SynchronousFallback)
    {
        Budget = budget ?? throw new ArgumentNullException(nameof(budget));
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        Options = options ?? new(); Kind = kind;
    }

    /// <summary>
    /// 供 CommunicationPublishExecution 处理消息发布与应答时使用的 Budget，按 CommunicationIoBudget 契约传递。
    /// <para>Carries budget as CommunicationIoBudget for publication and acknowledgement in CommunicationPublishExecution.</para>
    /// </summary>
    public CommunicationIoBudget Budget { get; }
    /// <summary>
    /// 供 CommunicationPublishExecution 处理消息发布与应答时使用的 Options，按 CommunicationPublishQueueOptions 契约传递。
    /// <para>Carries options as CommunicationPublishQueueOptions for publication and acknowledgement in CommunicationPublishExecution.</para>
    /// </summary>
    public CommunicationPublishQueueOptions Options { get; }
    /// <summary>
    /// 供 CommunicationPublishExecution 处理消息发布与应答时使用的 Kind，按 CommunicationIoKind 契约传递。
    /// <para>Carries kind as CommunicationIoKind for publication and acknowledgement in CommunicationPublishExecution.</para>
    /// </summary>
    public CommunicationIoKind Kind { get; }
}
