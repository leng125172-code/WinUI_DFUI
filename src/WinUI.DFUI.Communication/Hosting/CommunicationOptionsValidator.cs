// ============================================================================
// 文件名称 / File Name   : CommunicationOptionsValidator.cs
// 项目/模块 / Module      : WinUI.DFUI.Communication
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-08
// 修改记录 / History     : 2026-12-08 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 CommunicationServiceCollectionExtensions.cs 拆分 / Extracted from CommunicationServiceCollectionExtensions.cs
// 功能说明 / Description : 为 CommunicationServiceCollectionExtensions 提供 Validate 操作，调用范围由 CommunicationOptionsValidator 限定。
//                          Provides Validate operations for CommunicationServiceCollectionExtensions through CommunicationOptionsValidator.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-08
// 核心职责 / Core Duty   : 在 Communication 内协调调用方和 CommunicationServiceCollectionExtensions 的数据边界。
//                          Coordinates data exchanged with CommunicationServiceCollectionExtensions in Communication.
// 关键约束 / Constraints : 注册阶段不启动后台采集，服务由所属宿主管理。
//                          Do not start acquisition during registration. Let the host own services.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WinUI.DFUI.Communication.Abstractions;

namespace WinUI.DFUI.Communication;

internal sealed class CommunicationOptionsValidator(IEnumerable<CommunicationSessionRegistration> registrations,
    CommunicationConfigurationState state, CommunicationFactoryOwnership ownership)
    : IValidateOptions<CommunicationOptions>
{
    private readonly CommunicationSessionRegistration[] _registrations = registrations.ToArray();

    /// <summary>
    /// CommunicationOptionsValidator 处理 Validate 时使用 Any，结果受本次调用上下文约束。
    /// <para>Uses Any in the CommunicationOptionsValidator path for validate.</para>
    /// </summary>
    /// <param name="name">传给 Validate 的 string? 输入。 / string? input to Validate.</param>
    /// <param name="options">控制本次行为的配置选项。 / Options governing this operation.</param>
    /// <returns>供调用方继续处理的 ValidateOptionsResult 结果。 / ValidateOptionsResult result for the caller of validate.</returns>
    public ValidateOptionsResult Validate(string? name, CommunicationOptions options)
    {
        if (name is not null && name != Options.DefaultName) return ValidateOptionsResult.Skip;
        if (options.EnableConnections && _registrations.Any(r => ownership.HasRootFactory(r.FactoryType)))
            return ValidateOptionsResult.Fail("Active session factories must use scoped or transient ownership; a later module registered a root singleton factory.");
        var result = options.Compile(_registrations);
        if (result.Succeeded) state.PublishOnce(options.Snapshot);
        return result;
    }
}
