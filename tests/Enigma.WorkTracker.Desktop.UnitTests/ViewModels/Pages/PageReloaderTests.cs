using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.UnitTests.Fakes;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.WorkTracker.Desktop.UnitTests.ViewModels.Pages;

public sealed class PageReloaderTests
{
    private readonly RecordingFeedback _feedback = new();
    private readonly RecordingLogger<PageReloader> _log = new();

    private PageReloader Create(Func<Task<string?>> load) => Create(_ => load());

    private PageReloader Create(Func<CancellationToken, Task<string?>> load) => new(load, "The page could not be loaded", _feedback, _log);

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
    public async Task ACancelledLoad_EndsWithoutAWord()
    {
        PageReloader reloader = Create(async token =>
        {
            await Task.Delay(Timeout.Infinite, token);
            return null;
        });
        Task reloading = reloader.ReloadAsync();
        await reloader.ReloadAsync();

        reloader.Cancel();
        await reloading;

        Assert.Equal((false, false), (reloader.IsLoading, reloader.HasLoadError));
        Assert.Empty(_feedback.Shown);
        Assert.Empty(_log.Entries);
        reloader.Cancel();
    }

    [Fact]
    public async Task APageOpenedAgain_BeforeItsStoppedLoadHasEnded_IsLoaded()
    {
        TaskCompletionSource<string?> stopped = new();
        CancellationToken first = default;
        int loads = 0;
        PageReloader reloader = Create(token =>
        {
            if (++loads > 1)
            {
                return Task.FromResult<string?>("Loaded.");
            }

            first = token;
            return stopped.Task;
        });
        Task reloading = reloader.ReloadAsync();

        reloader.Cancel();
        await reloader.ReloadAsync();
        stopped.SetCanceled(first);
        await reloading;

        Assert.Equal((2, "Loaded.", false), (loads, reloader.LoadError, reloader.IsLoading));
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
        Assert.Equal([("Error", "The page could not be loaded. The application's log has the details.")], _feedback.Shown);

        await reloader.ReloadAsync();
        Assert.Equal((2, false), (loads, reloader.IsLoading));
    }
}
