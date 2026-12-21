// ============================================================================
// 文件名称 / File Name   : IDfuiModule.cs
// 项目/模块 / Module      : WinUI.DFUI.Modules
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 Module 中的模块服务与调用契约。
//                          Handles module contracts and services in Module.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-01
// 核心职责 / Core Duty   : 在 Modules 内协调调用方和 Module 的数据边界。
//                          Coordinates data exchanged with Module in Modules.
// 关键约束 / Constraints : 保持服务生命周期和调用方作用域一致，禁止隐式启动额外宿主。
//                          Match service lifetime to its owner without implicitly starting another host.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;

namespace WinUI.DFUI.Modules;

/// <summary>
/// 处理 Module 中的模块服务与调用契约。
/// <para>Composes service, page, message-handler and task registrations before building the host.</para>
/// </summary>
public interface IDfuiModule
{
    /// <summary>
    /// 在宿主构建前声明模块依赖，按注册的服务生命周期解析。
    /// <para>Declares module dependencies before host construction for resolution at the registered lifetime.</para>
    /// </summary>
    /// <param name="services">当前宿主的依赖注入上下文。 / Dependency injection context of the current host.</param>
    void ConfigureServices(IServiceCollection services);
}
