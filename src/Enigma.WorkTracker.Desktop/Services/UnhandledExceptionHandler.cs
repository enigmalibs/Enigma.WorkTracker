using System;
using System.Threading.Tasks;
using Avalonia.Threading;
using Microsoft.Extensions.Logging;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>
/// The last resort for an exception nobody caught: it is logged with its stack trace, and the user is told.
/// The application goes on when the exception came from the running window, so a form being edited is not lost;
/// it still ends when the start failed or when the process itself is no longer reliable.
/// </summary>
public sealed class UnhandledExceptionHandler : IDisposable
{
    internal const string Message = "Something went wrong, and the last action may not have finished. The details are in the log.";

    /// <summary>A failure that repeats, on a timer or at each pointer move, is logged each time and shown once.</summary>
    internal static readonly TimeSpan QuietPeriod = TimeSpan.FromSeconds(10);

    private readonly IUserFeedback _feedback;
    private readonly TimeProvider _time;
    private readonly ILogger<UnhandledExceptionHandler> _logger;
    private DateTimeOffset? _lastShown;
    private volatile bool _isShellOpen;

    public UnhandledExceptionHandler(IUserFeedback feedback, TimeProvider time, ILogger<UnhandledExceptionHandler> logger)
    {
        _feedback = feedback;
        _time = time;
        _logger = logger;
    }

    /// <summary>Starts listening. Call it once, on the UI thread, as soon as there is a log.</summary>
    public void Attach()
    {
        Dispatcher.UIThread.UnhandledException += OnDispatcherException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainException;
    }

    /// <summary>The window is up: from now on messages can be shown, and an exception no longer means a failed start.</summary>
    public void OnShellOpened() => _isShellOpen = true;

    public void Dispose()
    {
        Dispatcher.UIThread.UnhandledException -= OnDispatcherException;
        TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;
        AppDomain.CurrentDomain.UnhandledException -= OnDomainException;
    }

    /// <summary>Logs an exception that reached the UI thread's loop; <see langword="true"/> when the application goes on.</summary>
    internal bool HandleUiException(Exception exception)
    {
        _logger.LogCritical(exception, "Unhandled exception on the UI thread.");
        if (!_isShellOpen || exception is OutOfMemoryException or AccessViolationException)
        {
            return false;
        }

        Show();
        return true;
    }

    /// <summary>Logs the exception of a task nobody awaited.</summary>
    internal void HandleTaskException(Exception exception)
    {
        _logger.LogCritical(exception, "Unobserved exception of a background task.");
        if (_isShellOpen)
        {
            Show();
        }
    }

    private void OnDispatcherException(object sender, DispatcherUnhandledExceptionEventArgs e) => e.Handled = HandleUiException(e.Exception);

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        HandleTaskException(e.Exception);
        e.SetObserved();
    }

    // The runtime is ending the process: all that is left to do is to say why. The log file is written at each entry.
    private void OnDomainException(object sender, UnhandledExceptionEventArgs e)
        => _logger.LogCritical(e.ExceptionObject as Exception, "Unhandled exception; the application is closing.");

    private void Show()
    {
        DateTimeOffset now = _time.GetUtcNow();
        if (_lastShown is { } last && now - last < QuietPeriod)
        {
            return;
        }

        _lastShown = now;
        try
        {
            // Without the exception: it is in the log already.
            _feedback.Error(Message);
        }
        catch (Exception exception)
        {
            // Thrown from here, it would come back as the next unhandled exception.
            _logger.LogError(exception, "The unhandled exception could not be shown.");
        }
    }
}
