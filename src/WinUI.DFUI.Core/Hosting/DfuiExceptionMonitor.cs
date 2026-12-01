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

    public DfuiExceptionMonitor(Application? application, ILogger logger, Func<Exception, bool> showFatalPage)
    {
        _logger = logger;
        _showFatalPage = showFatalPage;
        AttachApplication(application);
        AppDomain.CurrentDomain.UnhandledException += OnDomainException;
        TaskScheduler.UnobservedTaskException += OnTaskException;
    }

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

    public void Dispose()
    {
        if (_application is not null)
            _application.UnhandledException -= OnXamlException;
        AppDomain.CurrentDomain.UnhandledException -= OnDomainException;
        TaskScheduler.UnobservedTaskException -= OnTaskException;
    }
}
