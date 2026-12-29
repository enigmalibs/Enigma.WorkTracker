using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Desktop.Services;
using Microsoft.Extensions.Logging;

namespace Enigma.WorkTracker.Desktop.ViewModels.Pages;

/// <summary>Makes the <see cref="PageReloader"/> of a page, and has it follow the data changes: a burst of them is one load.</summary>
public sealed class PageReloaderFactory
{
    internal static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(150);

    private readonly IDataChangeNotifier _notifier;
    private readonly UiTimerFactory _timers;
    private readonly IUserFeedback _feedback;
    private readonly ILogger<PageReloader> _logger;

    public PageReloaderFactory(IDataChangeNotifier notifier, UiTimerFactory timers, IUserFeedback feedback, ILogger<PageReloader> logger)
    {
        _notifier = notifier;
        _timers = timers;
        _feedback = feedback;
        _logger = logger;
    }

    /// <summary>The reloader lives as long as the application: for the pages kept for its whole run.</summary>
    /// <param name="load">Loads the page once; a text says why it has nothing to show, <see langword="null"/> that it has.</param>
    /// <param name="headline">What to say when a load fails: "The projects could not be loaded".</param>
    /// <param name="followsChanges">Whether a data change reloads the page now; always when left out.</param>
    public PageReloader Create(Func<CancellationToken, Task<string?>> load, string headline, Func<bool>? followsChanges = null)
    {
        PageReloader reloader = new(load, headline, _feedback, _logger);
        UiTimer settled = _timers.Create(() =>
        {
            if (followsChanges?.Invoke() ?? true)
            {
                reloader.Start();
            }
        });

        // Any thread: the assistant changes data from its own threads.
        _notifier.Changed += (_, _) => settled.StartOnce(Delay);
        return reloader;
    }
}
