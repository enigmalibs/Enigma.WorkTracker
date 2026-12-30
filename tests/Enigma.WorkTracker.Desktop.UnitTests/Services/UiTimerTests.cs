using System;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Services;

public sealed class UiTimerTests : IDisposable
{
    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    private readonly ManualTimeProvider _time = new();
    private readonly QueuedDispatcher _dispatcher = new();
    private readonly UiTimer _timer;
    private int _ticks;

    public UiTimerTests() => _timer = new UiTimerFactory(_time, _dispatcher).Create(() => _ticks++);

    public void Dispose() => _timer.Dispose();

    [Fact]
    public void ATick_RunsOnTheUiThread_Once()
    {
        _timer.StartOnce(Second);
        _time.Advance(Second);
        Assert.Equal((0, 1), (_ticks, _dispatcher.Waiting));

        _dispatcher.Run();
        _time.Advance(Second * 5);
        _dispatcher.Run();
        Assert.Equal(1, _ticks);
    }

    [Fact]
    public void StartingAgain_PutsTheTickOff()
    {
        _timer.StartOnce(Second);
        _time.Advance(Second * 0.9);
        _timer.StartOnce(Second);
        _time.Advance(Second * 0.9);
        _dispatcher.Run();
        Assert.Equal(0, _ticks);

        _time.Advance(Second * 0.1);
        _dispatcher.Run();
        Assert.Equal(1, _ticks);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void ATickAlreadyOnItsWay_IsDropped_WhenTheTimerIsStartedAgainOrStopped(bool startAgain, int expected)
    {
        _timer.StartOnce(Second);
        _time.Advance(Second);
        if (startAgain)
        {
            _timer.StartOnce(Second);
        }
        else
        {
            _timer.Dispose();
        }

        _dispatcher.Run();
        Assert.Equal(0, _ticks);

        _time.Advance(Second);
        _dispatcher.Run();
        Assert.Equal(expected, _ticks);
        Assert.Equal(0, _time.Running);
    }

    [Fact]
    public void ARepeatingTimer_TicksAtEachInterval_UntilItIsStopped()
    {
        _timer.StartRepeating(Second);
        _time.Advance(Second * 3);
        _dispatcher.Run();
        Assert.Equal(3, _ticks);

        _timer.Dispose();
        _time.Advance(Second * 3);
        _dispatcher.Run();
        Assert.Equal(3, _ticks);
    }
}
