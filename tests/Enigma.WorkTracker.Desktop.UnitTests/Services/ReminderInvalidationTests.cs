using System;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.Services;

public sealed class ReminderInvalidationTests : IDisposable
{
    private readonly DataChangeNotifier _notifier = new();
    private readonly FakeAppSettingsStore _settings = new();
    private readonly QueuedDispatcher _dispatcher = new();
    private readonly ManualTimeProvider _time = new();
    private readonly ReminderInvalidation _invalidation;
    private int _raised;

    public ReminderInvalidationTests()
    {
        _invalidation = new ReminderInvalidation(_notifier, _settings, _dispatcher, new UiTimerFactory(_time, _dispatcher));
        _invalidation.Invalidated += (_, _) => _raised++;
    }

    public void Dispose() => _invalidation.Dispose();

    [Fact]
    public async Task ADataChangeOrASettingsSave_IsRaisedOnTheUiThread()
    {
        _notifier.Notify(DataEntityKind.Task, DataChangeKind.Updated, Guid.NewGuid());
        Assert.Equal(0, _raised);
        _dispatcher.Run();
        Assert.Equal(1, _raised);

        await _settings.SaveAsync(new AppSettings(), TestContext.Current.CancellationToken);
        _dispatcher.Run();
        Assert.Equal(2, _raised);
    }

    [Fact]
    public void ManyChangesBeforeTheUiThreadRuns_AreRaisedOnce()
    {
        for (int change = 0; change < 5; change++)
        {
            _notifier.Notify(DataEntityKind.Task, DataChangeKind.Updated, Guid.NewGuid());
        }

        _dispatcher.Run();
        Assert.Equal(1, _raised);
    }

    [Fact]
    public void WithoutAnyChange_ItIsRaisedEvery15Minutes()
    {
        _time.Advance(TimeSpan.FromMinutes(14));
        _dispatcher.Run();
        Assert.Equal(0, _raised);

        for (int quarter = 1; quarter <= 3; quarter++)
        {
            _time.Advance(TimeSpan.FromMinutes(15));
            _dispatcher.Run();
            Assert.Equal(quarter, _raised);
        }
    }
}
