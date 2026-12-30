using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Desktop.Presentation;
using Enigma.WorkTracker.Desktop.Services;
using Microsoft.Extensions.Logging;

namespace Enigma.WorkTracker.Desktop.ViewModels.Pages;

/// <summary>
/// Loads a page, one load at a time, and says whether it is loading and why the last load failed. UI thread only.
/// </summary>
public sealed class PageReloader : ObservableObject
{
    private readonly Func<CancellationToken, Task<string?>> _load;
    private readonly string _headline;
    private readonly IUserFeedback _feedback;
    private readonly ILogger<PageReloader> _logger;
    private bool _reloading;
    private bool _queued;
    private CancellationTokenSource? _loading;

    /// <param name="load">Loads the page once; a text says why it has nothing to show, <see langword="null"/> that it has.</param>
    /// <param name="headline">What to say when a load fails: "The projects could not be loaded".</param>
    /// <param name="feedback">Shows the failures nothing awaits.</param>
    /// <param name="logger">Keeps the failures the page only shows as a text.</param>
    internal PageReloader(Func<CancellationToken, Task<string?>> load, string headline, IUserFeedback feedback, ILogger<PageReloader> logger)
    {
        _load = load;
        _headline = headline;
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
                await LoadOnceAsync();
            }
            while (_queued);
        }
        catch (StorageException exception)
        {
            _logger.LogError(exception, "A page load failed: {Headline}.", _headline);
            LoadError = FailureText.Describe(_headline, exception);
        }
        finally
        {
            _reloading = false;
            IsLoading = false;
        }
    }

    /// <summary>
    /// Stops the load that runs, and drops the one asked for after it: the page was left. It says nothing about it, and
    /// loads again when it is asked to, even before the stopped load has ended.
    /// </summary>
    public void Cancel()
    {
        _queued = false;
        _loading?.Cancel();
    }

    private async Task LoadOnceAsync()
    {
        using CancellationTokenSource loading = new();
        _loading = loading;
        try
        {
            LoadError = await _load(loading.Token);
        }
        catch (OperationCanceledException) when (loading.IsCancellationRequested)
        {
            // Asked for: the page keeps what it showed.
        }
        finally
        {
            _loading = null;
        }
    }

    /// <summary>Loads the page where nothing can await it.</summary>
    public void Start() => ReloadAsync().Observe(_feedback, _headline);
}
