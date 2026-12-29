using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.UnitTests.Headless;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Pages;

public sealed class PageReloaderTests
{
    private readonly RecordingFeedback _feedback = new();
    private readonly RecordingLogger<PageReloader> _log = new();
    private readonly HeadlessSession _session;
    private bool _followsChanges = true;

    public PageReloaderTests(HeadlessSession session) => _session = session;

    private PageReloader Create(Func<Task<string?>> load) => new(load, "The page could not be loaded", () => _followsChanges, _feedback, _log);

    [Fact]
    public async Task ALoad_ShowsThatItRuns_ThenWhyThereIsNothing()
    {
        TaskCompletionSource<string?> load = new();
        PageReloader reloader = Create(() => load.Task);

        Task reloading = reloader.ReloadAsync();
        Assert.True(reloader.IsLoading);

        load.SetResult("Nothing here.");
        await reloading;
        Assert.False(reloader.IsLoading);
        Assert.Equal((true, "Nothing here."), (reloader.HasLoadError, reloader.LoadError));
    }

    [Fact]
    public async Task RequestsDuringALoad_RunOneMoreAfterIt()
    {
        List<TaskCompletionSource<string?>> loads = [];
        PageReloader reloader = Create(() =>
        {
            TaskCompletionSource<string?> load = new();
            loads.Add(load);
            return load.Task;
        });

        Task first = reloader.ReloadAsync();
        Assert.True(reloader.ReloadAsync().IsCompletedSuccessfully);
        Assert.True(reloader.ReloadAsync().IsCompletedSuccessfully);
        Assert.Single(loads);

        loads[0].SetResult(null);
        Assert.Equal(2, loads.Count);
        Assert.True(reloader.IsLoading);

        loads[1].SetResult(null);
        await first;
        Assert.Equal(2, loads.Count);
        Assert.False(reloader.IsLoading);
    }

    [Fact]
    public async Task AStorageFailure_IsShownOnThePage_UntilALoadSucceeds_AndLogged()
    {
        bool fails = true;
        StorageException failure = new("disk full");
        PageReloader reloader = Create(() => fails ? throw failure : Task.FromResult<string?>(null));

        await reloader.ReloadAsync();
        Assert.Equal("The page could not be loaded: disk full", reloader.LoadError);
        Assert.False(reloader.IsLoading);
        Assert.Empty(_feedback.Shown);

        fails = false;
        await reloader.ReloadAsync();
        Assert.False(reloader.HasLoadError);
        Assert.Equal([(LogLevel.Error, "A page load failed: The page could not be loaded.", failure)], _log.Entries);
    }

    [Fact]
    public async Task AnUnexpectedFailure_IsShownAsAMessage_AndTheNextLoadRuns()
    {
        int loads = 0;
        PageReloader reloader = Create(() => ++loads == 1 ? throw new InvalidOperationException("bad state") : Task.FromResult<string?>(null));

        reloader.Start();
        Assert.Equal([("Error", "The page could not be loaded: bad state")], _feedback.Shown);

        await reloader.ReloadAsync();
        Assert.Equal((2, false), (loads, reloader.IsLoading));
    }

    [Fact]
    public async Task AChangeThatChangedNothing_DoesNotLoad()
    {
        int loads = 0;
        PageReloader reloader = Create(() => Count(ref loads));

        await reloader.ReloadAfterAsync(null);
        await reloader.ReloadAfterAsync(Task.FromResult(false));
        Assert.Equal(0, loads);

        await reloader.ReloadAfterAsync(Task.FromResult(true));
        Assert.Equal(1, loads);
    }

    [Fact]
    public Task ABurstOfDataChanges_IsOneLoad_AndNoneOnAHiddenPage() => _session.RunAsync(
        async shell =>
        {
            int loads = 0;
            PageReloader reloader = Create(() => Count(ref loads));

            for (int change = 0; change < 5; change++)
            {
                reloader.OnDataChanged();
            }

            Assert.Equal(0, loads);
            await shell.WaitAsync(() => loads > 0, "the load after the changes");
            await Task.Delay(PageReloader.Delay * 2, TestContext.Current.CancellationToken);
            Assert.Equal(1, loads);

            _followsChanges = false;
            reloader.OnDataChanged();
            await Task.Delay(PageReloader.Delay * 3, TestContext.Current.CancellationToken);
            Assert.Equal(1, loads);
        },
        TestContext.Current.CancellationToken);

    private static Task<string?> Count(ref int loads)
    {
        loads++;
        return Task.FromResult<string?>(null);
    }
}
