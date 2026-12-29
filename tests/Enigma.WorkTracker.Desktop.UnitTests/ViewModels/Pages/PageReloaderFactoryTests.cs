using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Pages;

public sealed class PageReloaderFactoryTests
{
    private readonly DataChangeNotifier _notifier = new();
    private readonly QueuedDispatcher _dispatcher = new();
    private readonly ManualTimeProvider _time = new();
    private readonly PageReloaderFactory _factory;
    private int _loads;

    public PageReloaderFactoryTests()
        => _factory = new PageReloaderFactory(_notifier, new UiTimerFactory(_time, _dispatcher), new RecordingFeedback(), new RecordingLogger<PageReloader>());

    [Fact]
    public void ABurstOfDataChanges_IsOneLoad_OnceItHasSettled()
    {
        _factory.Create(LoadAsync, "The page could not be loaded");

        for (int change = 0; change < 5; change++)
        {
            Change();
            Pass(PageReloaderFactory.Delay * 0.9);
            Assert.Equal(0, _loads);
        }

        Pass(PageReloaderFactory.Delay * 0.1);
        Assert.Equal(1, _loads);

        Pass(PageReloaderFactory.Delay * 10);
        Assert.Equal(1, _loads);
    }

    [Fact]
    public void AHiddenPage_DoesNotFollowTheChanges()
    {
        bool isShown = false;
        _factory.Create(LoadAsync, "The page could not be loaded", () => isShown);

        Change();
        Pass(PageReloaderFactory.Delay);
        Assert.Equal(0, _loads);

        // Decided when the changes have settled, not when they arrive.
        Change();
        isShown = true;
        Pass(PageReloaderFactory.Delay);
        Assert.Equal(1, _loads);
    }

    private void Change() => _notifier.Notify(DataEntityKind.Task, DataChangeKind.Updated, Guid.NewGuid());

    private void Pass(TimeSpan time)
    {
        _time.Advance(time);
        _dispatcher.Run();
    }

    private Task<string?> LoadAsync(CancellationToken cancellationToken)
    {
        _loads++;
        return Task.FromResult<string?>(null);
    }
}
