using System;
using System.Threading.Tasks;
using Avalonia.Threading;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Desktop.Services;
using Microsoft.Extensions.Logging;

namespace Enigma.WorkTracker.Desktop.ViewModels.Pages;

/// <summary>Makes the <see cref="PageReloader"/> of a page, which follows the data changes.</summary>
public sealed class PageReloaderFactory
{
    private readonly IDataChangeNotifier _notifier;
    private readonly IUserFeedback _feedback;
    private readonly ILogger<PageReloader> _logger;

    public PageReloaderFactory(IDataChangeNotifier notifier, IUserFeedback feedback, ILogger<PageReloader> logger)
    {
        _notifier = notifier;
        _feedback = feedback;
        _logger = logger;
    }

    /// <summary>The reloader lives as long as the application: for the pages kept for its whole run.</summary>
    /// <param name="load">Loads the page once; a text says why it has nothing to show, <see langword="null"/> that it has.</param>
    /// <param name="headline">What to say when a load fails: "The projects could not be loaded".</param>
    /// <param name="followsChanges">Whether a data change reloads the page now; always when left out.</param>
    public PageReloader Create(Func<Task<string?>> load, string headline, Func<bool>? followsChanges = null)
    {
        PageReloader reloader = new(load, headline, followsChanges ?? (() => true), _feedback, _logger);

        // Any thread: the assistant changes data from its own threads.
        _notifier.Changed += (_, _) => Dispatcher.UIThread.Post(reloader.OnDataChanged);
        return reloader;
    }
}
