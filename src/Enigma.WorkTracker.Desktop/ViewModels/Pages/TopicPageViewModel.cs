using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.ViewModels.Projects;

namespace Enigma.WorkTracker.Desktop.ViewModels.Pages;

/// <summary>
/// The page of one topic: its tasks and its timeline. It is not listed in the rail: the Projects page and the
/// Dashboard open it with the topic's id as the navigation parameter.
/// </summary>
public sealed class TopicPageViewModel : ObservableObject, INavigationViewModel, IRefreshablePage
{
    private readonly CurrentTopic _topic;

    public TopicPageViewModel(CurrentTopic topic, PageReloaderFactory reloaders, IPageNavigator navigator, TopicPaneViewModel pane)
    {
        ArgumentNullException.ThrowIfNull(reloaders);
        ArgumentNullException.ThrowIfNull(navigator);
        ArgumentNullException.ThrowIfNull(pane);
        _topic = topic;
        Pane = pane;

        // A hidden page loads when it appears again.
        Reload = reloaders.Create(LoadAsync, "The topic could not be loaded", () => _topic.IsShown);

        RefreshCommand = new AsyncRelayCommand(Reload.ReloadAsync);
        BackCommand = new RelayCommand(() => navigator.NavigateTo(AppPage.Projects));

        // A share of the height means nothing as a share of the width: another layout starts from its default.
        pane.Layout.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(TopicLayoutViewModel.Orientation))
            {
                SplitRatio = null;
            }
        };
    }

    /// <summary>The topic's title, counts, description, tasks and timeline.</summary>
    public TopicPaneViewModel Pane { get; }

    /// <summary>
    /// The share of the room the user gave the tasks by dragging the separator, in the current layout; null
    /// until they do.
    /// </summary>
    public double? SplitRatio { get; set; }

    /// <summary>The loads of the page: whether one runs, and why the last one failed or found no topic.</summary>
    public PageReloader Reload { get; }

    /// <summary>The last load found the topic.</summary>
    public bool HasTopic { get; private set => SetProperty(ref field, value); }

    public AsyncRelayCommand RefreshCommand { get; }

    IAsyncRelayCommand IRefreshablePage.RefreshCommand => RefreshCommand;

    /// <summary>Goes to the Projects page.</summary>
    public RelayCommand BackCommand { get; }

    public Task OnAppearingAsync(object? parameter = null)
    {
        if (parameter is Guid id && _topic.Open(id))
        {
            HasTopic = false;
            SplitRatio = null;
        }

        _topic.IsShown = true;
        return Reload.ReloadAsync();
    }

    public Task<bool> OnDisappearingAsync()
    {
        // The page never refuses to be left, so it is no longer visible from here on.
        _topic.IsShown = false;
        Reload.Cancel();
        return Task.FromResult(true);
    }

    // Never navigates: a missing topic shows its message and the Back button.
    private async Task<string?> LoadAsync(CancellationToken cancellationToken)
    {
        if (_topic.Id is null)
        {
            return null;
        }

        if (await _topic.FindAsync(cancellationToken) is not { } found)
        {
            HasTopic = false;
            return "This topic no longer exists.";
        }

        HasTopic = true;
        await Pane.ShowAsync(found, cancellationToken);
        return null;
    }
}
