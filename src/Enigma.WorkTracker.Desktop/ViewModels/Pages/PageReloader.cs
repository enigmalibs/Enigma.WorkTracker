using System;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Desktop.Services;
using Microsoft.Extensions.Logging;

namespace Enigma.WorkTracker.Desktop.ViewModels.Pages;

/// <summary>
/// Loads a page and keeps it up to date: one load at a time, a burst of data changes is one load, and the page
/// shows whether it is loading and why the last load failed. UI thread only.
/// </summary>
public sealed class PageReloader : ObservableObject
{
    internal static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(150);

    private readonly Func<Task<string?>> _load;
    private readonly string _headline;
    private readonly Func<bool> _followsChanges;
    private readonly IUserFeedback _feedback;
    private readonly ILogger<PageReloader> _logger;
    private DispatcherTimer? _timer;
    private bool _reloading;
    private bool _queued;

    /// <param name="load">Loads the page once; a text says why it has nothing to show, <see langword="null"/> that it has.</param>
    /// <param name="headline">What to say when a load fails: "The projects could not be loaded".</param>
    /// <param name="followsChanges">Whether a data change reloads the page now.</param>
    /// <param name="feedback">Shows the failures nothing awaits.</param>
    /// <param name="logger">Keeps the failures the page only shows as a text.</param>
    internal PageReloader(Func<Task<string?>> load, string headline, Func<bool> followsChanges, IUserFeedback feedback, ILogger<PageReloader> logger)
    {
        _load = load;
        _headline = headline;
        _followsChanges = followsChanges;
        _feedback = feedback;
        _logger = logger;
    }

    public bool IsLoading { get; private set => SetProperty(ref field, value); }

    /// <summary>Why the last load failed or found nothing; <see langword="null"/> after a successful one.</summary>
    public string? LoadError
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasLoadError));
            }
        }
    }

    public bool HasLoadError => LoadError is not null;

    /// <summary>Loads the page. During a load it only asks for one more after it, and returns.</summary>
    public async Task ReloadAsync()
    {
        if (_reloading)
        {
            _queued = true;
            return;
        }

        _reloading = true;
        IsLoading = true;
        try
        {
            do
            {
                _queued = false;
                LoadError = await _load();
            }
            while (_queued);
        }
        catch (StorageException exception)
        {
            _logger.LogError(exception, "A page load failed: {Headline}.", _headline);
            LoadError = $"{_headline}: {exception.Message}";
        }
        finally
        {
            _reloading = false;
            IsLoading = false;
        }
    }

    /// <summary>Loads the page where nothing can await it.</summary>
    public void Start() => ReloadAsync().Observe(_feedback, _headline);

    /// <summary>Loads the page once <paramref name="change"/> says that it changed something.</summary>
    public async Task ReloadAfterAsync(Task<bool>? change)
    {
        if (change is not null && await change)
        {
            await ReloadAsync();
        }
    }

    /// <summary>As <see cref="ReloadAfterAsync"/>, where nothing can await it; <paramref name="headline"/> starts the message of a failure.</summary>
    public void StartAfter(Task<bool> change, string headline) => ReloadAfterAsync(change).Observe(_feedback, headline);

    /// <summary>The data changed: loads the page once the changes have settled.</summary>
    internal void OnDataChanged()
    {
        // Created here, on the UI thread that owns it. Restarting it makes a burst of changes one reload.
        if (_timer is null)
        {
            _timer = new DispatcherTimer { Interval = Delay };
            _timer.Tick += OnTick;
        }

        _timer.Stop();
        _timer.Start();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        _timer?.Stop();
        if (_followsChanges())
        {
            Start();
        }
    }
}
