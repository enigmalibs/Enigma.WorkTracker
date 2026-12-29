using System;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Makes the timers of the application, all on its one clock.</summary>
public sealed class UiTimerFactory
{
    private readonly TimeProvider _time;
    private readonly IUiDispatcher _dispatcher;

    public UiTimerFactory(TimeProvider time, IUiDispatcher dispatcher)
    {
        _time = time;
        _dispatcher = dispatcher;
    }

    /// <summary>A timer, not started, that calls <paramref name="tick"/> on the UI thread.</summary>
    public UiTimer Create(Action tick) => new(_time, _dispatcher, tick);
}
