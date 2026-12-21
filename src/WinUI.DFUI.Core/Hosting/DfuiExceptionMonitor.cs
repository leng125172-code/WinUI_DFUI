// ============================================================================
// 文件名称 / File Name   : DfuiExceptionMonitor.cs
// 项目/模块 / Module      : WinUI.DFUI.Hosting
// 创建人员 / Author      : leng125172-code
// 创建时间 / Created     : 2026-12-01
// 修改记录 / History     : 2026-12-01 leng125172-code 首次纳入版本库 / First tracked revision
//                          2026-12-16 Codex 补充双语说明 / Added bilingual documentation
// 功能说明 / Description : 处理 ExceptionMonitor 中的异常收集与上报。
//                          Handles exception reporting in ExceptionMonitor.
// ----------------------------------------------------------------------------
// AI 修改 / AI Edit      : Codex / GPT-6，仅补充说明 / Documentation only
// 核心职责 / Core Duty   : 在 Hosting 内协调调用方和 ExceptionMonitor 的数据边界。
//                          Coordinates data exchanged with ExceptionMonitor in Hosting.
// 关键约束 / Constraints : 保留原始错误类别，避免重复记录和敏感信息泄露。
//                          Preserve the error category while avoiding duplicates and sensitive detail.
// 审核状态 / Review      : [ ] 待人工复核 (Pending Human Review)  [ ] 单元测试已通过 (Unit Tests Passed)
// ============================================================================
using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;

namespace WinUI.DFUI.Hosting;

internal sealed class DfuiExceptionMonitor : IDisposable
{
    private Application? _application;
    private readonly ILogger _logger;
    private readonly Func<Exception, bool> _showFatalPage;
    private DfuiFileLoggerProvider? _shutdownFileLog;
    private bool _finalShutdown;

    /// <summary>
    /// 为 DfuiExceptionMonitor 绑定本次使用的依赖与初始条件（application, logger, showFatalPage）。
    /// <para>Initializes DfuiExceptionMonitor with the supplied application, logger, showFatalPage context.</para>
    /// </summary>
    /// <param name="application">传给 AttachApplication 的 Application? 输入。 / Application? input to AttachApplication.</param>
    /// <param name="logger">接收诊断事件的日志接口，禁止记录凭据。 / Diagnostic sink that must not receive credentials.</param>
    /// <param name="showFatalPage">本次调用使用的 showFatalPage 委托，由调用方提供。 / Caller-provided delegate for show fatal page.</param>
    public DfuiExceptionMonitor(Application? application, ILogger logger, Func<Exception, bool> showFatalPage)
    {
        _logger = logger;
        _showFatalPage = showFatalPage;
        AttachApplication(application);
        AppDomain.CurrentDomain.UnhandledException += OnDomainException;
        TaskScheduler.UnobservedTaskException += OnTaskException;
    }

    /// <summary>
    /// 为 DfuiExceptionMonitor 约定 Attach Application 的调用边界，依据异常收集与上报的当前状态处理。
    /// <para>Defines the attach application operation for exception reporting within DfuiExceptionMonitor.</para>
    /// </summary>
    /// <param name="application">传给 AttachApplication 的 Application? 输入。 / Application? input to AttachApplication.</param>
    public void AttachApplication(Application? application)
    {
        if (_application is not null || application is null)
            return;
        _application = application;
        application.UnhandledException += OnXamlException;
    }

    private void OnXamlException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs args)
    {
        Report(LogLevel.Critical, args.Exception, "WinUI.UnhandledException");
        try
        {
            if (_showFatalPage(args.Exception))
                args.Handled = true;
        }
        catch (Exception error)
        {
            Report(LogLevel.Error, error, "WinUI.FatalErrorPage");
        }
    }

    private void OnDomainException(object sender, System.UnhandledExceptionEventArgs args)
    {
        Report(LogLevel.Critical, args.ExceptionObject as Exception,
            args.IsTerminating ? "AppDomain.UnhandledException.Terminating" : "AppDomain.UnhandledException");
    }

    private void OnTaskException(object? sender, UnobservedTaskExceptionEventArgs args)
    {
        Report(LogLevel.Error, args.Exception, "TaskScheduler.UnobservedTaskException");
        args.SetObserved();
    }

    internal void BeginFinalShutdown(DfuiFileLoggerProvider? fileLog)
    {
        _shutdownFileLog = fileLog;
        Volatile.Write(ref _finalShutdown, true);
    }

    internal void Report(LogLevel level, Exception? error, string origin)
    {
        try
        {
            if (!Volatile.Read(ref _finalShutdown))
                _logger.Log(level, error, "DFUI exception boundary {Origin}", origin);
            else if (_shutdownFileLog?.TryWriteShutdownException(level, error, origin) != true)
                Trace.TraceError("DFUI exception boundary {0}: {1}", origin, error);
        }
        catch (Exception loggingError) { Trace.TraceError("DFUI exception boundary {0}: {1}. Logging failed: {2}", origin, error, loggingError); }
    }

    /// <inheritdoc />
    /// <remarks>
    /// 结束当前实例持有的资源生命周期，释放后调用方不得继续使用该实例。
    /// <para>Ends this instance's ownership of resources. Callers must stop using it after disposal.</para>
    /// </remarks>
    public void Dispose()
    {
        if (_application is not null)
            _application.UnhandledException -= OnXamlException;
        AppDomain.CurrentDomain.UnhandledException -= OnDomainException;
        TaskScheduler.UnobservedTaskException -= OnTaskException;
    }
}
