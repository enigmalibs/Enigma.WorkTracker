using System;
using System.Threading;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>A timer that ticks on the UI thread, and that any thread may start, start again or stop.</summary>
public sealed class UiTimer : IDisposable
{
    private readonly TimeProvider _time;
    private readonly IUiDispatcher _dispatcher;
    private readonly Action _tick;
    private readonly Lock _gate = new();
    private ITimer? _timer;
    private object? _run;

    internal UiTimer(TimeProvider time, IUiDispatcher dispatcher, Action tick)
    {
        _time = time;
        _dispatcher = dispatcher;
        _tick = tick;
    }

    /// <summary>Ticks once after <paramref name="delay"/>; a tick still to come is forgotten.</summary>
    public void StartOnce(TimeSpan delay) => Start(delay, Timeout.InfiniteTimeSpan);

    /// <summary>Ticks every <paramref name="interval"/>; a tick still to come is forgotten.</summary>
    public void StartRepeating(TimeSpan interval) => Start(interval, interval);

    public void Dispose()
    {
        lock (_gate)
        {
            _timer?.Dispose();
            _timer = null;
            _run = null;
        }
    }

    private void Start(TimeSpan delay, TimeSpan period)
    {
        lock (_gate)
        {
            _timer?.Dispose();
            object run = new();
            _run = run;
            _timer = _time.CreateTimer(_ => _dispatcher.Post(() => Tick(run)), null, delay, period);
        }
    }

    private void Tick(object run)
    {
        // A tick of an earlier start may have been on its way when the timer was started again.
        lock (_gate)
        {
            if (run != _run)
            {
                return;
            }
        }

        _tick();
    }
}
