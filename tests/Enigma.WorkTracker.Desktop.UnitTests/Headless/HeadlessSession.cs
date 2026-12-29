using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Logging;
using Enigma.WorkTracker.Desktop.UnitTests.Headless;
using Xunit;

[assembly: AssemblyFixture(typeof(HeadlessSession))]

namespace Enigma.WorkTracker.Desktop.UnitTests.Headless;

/// <summary>One Avalonia UI thread without a screen, shared by the tests of the assembly that load views.</summary>
public sealed class HeadlessSession : IDisposable
{
    private readonly HeadlessUnitTestSession _session = HeadlessUnitTestSession.StartNew(typeof(HeadlessAppBuilder));

    /// <summary>
    /// Runs a test in the application's own window, and fails it on a binding error: Avalonia only logs those,
    /// and the control stays empty.
    /// </summary>
    public async Task RunAsync(Func<HeadlessShell, Task> test, CancellationToken cancellationToken)
    {
        try
        {
            await _session.Dispatch(() => RunInWindowAsync(test, cancellationToken), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            // The session completes the task on its own thread, and what follows a test would run there: the
            // last test's would dispose the session, which waits for that thread.
            await Task.Yield();
        }
    }

    private static async Task<bool> RunInWindowAsync(Func<HeadlessShell, Task> test, CancellationToken cancellationToken)
    {
        BindingErrors errors = new();
        ILogSink? previous = Logger.Sink;
        Logger.Sink = errors;
        try
        {
            await using HeadlessShell shell = await HeadlessShell.OpenAsync(cancellationToken);
            await test(shell);
        }
        finally
        {
            Logger.Sink = previous;
        }

        Assert.Empty(errors.Messages);
        return true;
    }

    public void Dispose() => _session.Dispose();

    private sealed class BindingErrors : ILogSink
    {
        public List<string> Messages { get; } = [];

        public bool IsEnabled(LogEventLevel level, string area) => level >= LogEventLevel.Warning && area == LogArea.Binding;

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate) => Log(level, area, source, messageTemplate, []);

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues)
        {
            if (IsEnabled(level, area))
            {
                Messages.Add($"{source?.GetType().Name}: {messageTemplate} [{string.Join(" | ", propertyValues)}]");
            }
        }
    }
}

/// <summary>What <see cref="HeadlessUnitTestSession"/> starts.</summary>
public static class HeadlessAppBuilder
{
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<HeadlessApp>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}

/// <summary>The application's styles and resources, without its start: a test builds its own services and window.</summary>
public sealed class HeadlessApp : App
{
    public override void OnFrameworkInitializationCompleted()
    {
    }
}
