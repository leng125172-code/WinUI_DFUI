// ============================================================================
// 文件名称 / File Name   : DfuiBufferLoggerProvider.cs
// 项目/模块 / Module      : WinUI.DFUI.Logging
// 创建人员 / Author      : Codex (AI Assisted)
// 创建时间 / Created     : 2026-12-02
// 修改记录 / History     : 2026-12-02 Codex 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
//                          2026-12-21 Codex 从 DfuiLogBuffer.cs 拆分 / Extracted from DfuiLogBuffer.cs
// 功能说明 / Description : 为 DfuiLogBuffer 提供 CreateLogger, Dispose, BufferLogger 操作，调用范围由 DfuiBufferLoggerProvider 限定。
//                          Provides CreateLogger, Dispose, BufferLogger operations for DfuiLogBuffer through DfuiBufferLoggerProvider.
// ----------------------------------------------------------------------------
// [AI-Generated]
// 生成工具 / AI Tool     : Codex (原模型未记录 / Original model unrecorded), 2026-12-16 Codex / GPT-6
// 生成时间 / Generated   : 2026-12-02
// 核心职责 / Core Duty   : 在 Logging 内协调调用方和 LogBuffer 的数据边界。
//                          Coordinates data exchanged with LogBuffer in Logging.
// 关键约束 / Constraints : 诊断信息不得包含凭据或未脱敏的设备数据。
//                          Keep credentials and unredacted device data out of diagnostics.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.UI.Xaml.Data;

namespace WinUI.DFUI.Logging;

[ProviderAlias("DfuiBuffer")]
internal sealed class DfuiBufferLoggerProvider(IDfuiLogBuffer buffer, IOptions<DfuiLogBufferOptions> options) : ILoggerProvider
{
    private readonly LogLevel _minimum = options.Value.MinimumLevel;
    private readonly IDfuiLogBuffer _buffer = buffer;
    private int _disposed;
    /// <summary>
    /// DfuiBufferLoggerProvider 处理 Create Logger 时使用 BufferLogger，结果受本次调用上下文约束。
    /// <para>Uses BufferLogger in the DfuiBufferLoggerProvider path for create logger.</para>
    /// </summary>
    /// <param name="categoryName">传给 BufferLogger 的 string 输入。 / string input to BufferLogger.</param>
    /// <returns>供调用方继续处理的 ILogger 结果。 / ILogger result for the caller of create logger.</returns>
    public ILogger CreateLogger(string categoryName) => new BufferLogger(this, categoryName);
    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public void Dispose() => Interlocked.Exchange(ref _disposed, 1);
    private sealed class BufferLogger(DfuiBufferLoggerProvider owner, string category) : ILogger
    {
        /// <summary>
        /// 为 BufferLogger 约定 Begin Scope 的调用边界，依据日志记录与显示的当前状态处理。
        /// <para>Defines the begin scope operation for log capture and display within BufferLogger.</para>
        /// </summary>
        /// <typeparam name="TState">约束 BeginScope 所用的 TState 类型。 / Type used for the TState contract in BeginScope.</typeparam>
        /// <param name="state">本次调用的 state 输入，按 TState 约定处理。 / TState input for state in this operation.</param>
        /// <returns>可用时返回 IDisposable，否则为空。 / A IDisposable when available, otherwise null.</returns>
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        /// <summary>
        /// BufferLogger 处理 Is Enabled 时使用 Read，结果受本次调用上下文约束。
        /// <para>Uses Read in the BufferLogger path for is enabled.</para>
        /// </summary>
        /// <param name="level">传给 IsEnabled 的 LogLevel 输入。 / LogLevel input to IsEnabled.</param>
        /// <returns>满足 IsEnabled 判定条件时为真。 / True when the is enabled condition holds.</returns>
        public bool IsEnabled(LogLevel level) => Volatile.Read(ref owner._disposed) == 0 && level >= owner._minimum && level < LogLevel.None;
        /// <summary>
        /// BufferLogger 处理 Log 时使用 IsEnabled，结果受本次调用上下文约束。
        /// <para>Uses IsEnabled in the BufferLogger path for log.</para>
        /// </summary>
        /// <typeparam name="TState">约束 Log 所用的 TState 类型。 / Type used for the TState contract in Log.</typeparam>
        /// <param name="level">传给 Write 的 LogLevel 输入。 / LogLevel input to Write.</param>
        /// <param name="eventId">用于关联诊断事件的标识，不能依赖本地化消息文本。 / Identifier for correlating diagnostic events independently of localized messages.</param>
        /// <param name="state">本次调用的 state 输入，按 TState 约定处理。 / TState input for state in this operation.</param>
        /// <param name="exception">保留原始故障原因，向用户展示或记录前需去除敏感内容。 / Original cause for diagnostics. Redact sensitive data before display or logging.</param>
        /// <param name="formatter">本次调用使用的 formatter 委托，由调用方提供。 / Caller-provided delegate for formatter.</param>
        public void Log<TState>(LogLevel level, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(level)) owner._buffer.Write(level, category, formatter(state, exception), exception?.ToString(), eventId.Id);
        }
    }
}
