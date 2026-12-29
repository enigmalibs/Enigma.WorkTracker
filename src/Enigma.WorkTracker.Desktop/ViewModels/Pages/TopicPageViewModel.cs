using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.ViewModels.Projects;

namespace Enigma.WorkTracker.Desktop.ViewModels.Pages;

/// <summary>
/// The page of one topic: its tasks and its timeline. It is not listed in the rail: the Projects page and the
/// Dashboard open it with the topic's id as the navigation parameter.
/// </summary>
public sealed class TopicPageViewModel : ObservableObject, INavigationViewModel, IRefreshablePage
{
    private static readonly TimeSpan ReloadDelay = TimeSpan.FromMilliseconds(150);

    private readonly IWorkspaceService _workspace;
    private readonly IUserFeedback _feedback;
    private DispatcherTimer? _reloadTimer;
    private bool _reloading;
    private bool _reloadQueued;

    public TopicPageViewModel(IWorkspaceService workspace, IDataChangeNotifier notifier, PageShell shell, TopicPaneViewModel pane)
    {
        ArgumentNullException.ThrowIfNull(notifier);
        ArgumentNullException.ThrowIfNull(shell);
        ArgumentNullException.ThrowIfNull(pane);
        _workspace = workspace;
        _feedback = shell.Feedback;
        Pane = pane;

        RefreshCommand = new AsyncRelayCommand(ReloadAsync);
        BackCommand = new RelayCommand(() => shell.Navigator.NavigateTo(AppPage.Projects));

        // A share of the height means nothing as a share of the width: another layout starts from its default.
        pane.Layout.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(TopicLayoutViewModel.Orientation))
            {
                SplitRatio = null;
            }
        };

        // Any thread: the assistant changes data from its own threads.
        notifier.Changed += (_, _) => Dispatcher.UIThread.Post(RestartReloadTimer);
    }

    /// <summary>The topic's title, counts, description, tasks and timeline.</summary>
    public TopicPaneViewModel Pane { get; }

    /// <summary>The topic the page shows; <see langword="null"/> before it is first opened.</summary>
    public Guid? TopicId { get; private set; }

    /// <summary>The topic and its project; <see langword="null"/> until a load found the topic.</summary>
    public TopicLocation? Location { get; private set; }

    /// <summary>Whether this page is the visible one: between its appearing and its disappearing.</summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// The share of the room the user gave the tasks by dragging the separator, in the current layout; null
    /// until they do.
    /// </summary>
    public double? SplitRatio { get; set; }

    public bool IsLoading { get; private set => SetProperty(ref field, value); }

    /// <summary>The last load found the topic.</summary>
    public bool HasTopic { get; private set => SetProperty(ref field, value); }

    /// <summary>Why the last load failed or found no topic; <see langword="null"/> after a successful one.</summary>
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

    public AsyncRelayCommand RefreshCommand { get; }

    IAsyncRelayCommand IRefreshablePage.RefreshCommand => RefreshCommand;

    /// <summary>Goes to the Projects page.</summary>
    public RelayCommand BackCommand { get; }

    public Task OnAppearingAsync(object? parameter = null)
    {
        if (parameter is Guid id && id != TopicId)
        {
            TopicId = id;
            Location = null;
            HasTopic = false;
            SplitRatio = null;
        }

        IsActive = true;
        return ReloadAsync();
    }

    public Task<bool> OnDisappearingAsync()
    {
        // The page never refuses to be left, so it is no longer visible from here on.
        IsActive = false;
        return Task.FromResult(true);
    }

    private void RestartReloadTimer()
    {
        // Created here, on the UI thread that owns it. Restarting it makes a burst of changes one reload.
        if (_reloadTimer is null)
        {
            _reloadTimer = new DispatcherTimer { Interval = ReloadDelay };
            _reloadTimer.Tick += OnReloadTimerTick;
        }

        _reloadTimer.Stop();
        _reloadTimer.Start();
    }

    private void OnReloadTimerTick(object? sender, EventArgs e)
    {
        _reloadTimer?.Stop();

        // A hidden page reloads when it appears again.
        if (IsActive)
        {
            ReloadAsync().Observe(_feedback, "The topic could not be loaded");
        }
    }

    private async Task ReloadAsync()
    {
        // One load at a time: a request during a load runs one more load after it.
        if (_reloading)
        {
            _reloadQueued = true;
            return;
        }

        _reloading = true;
        IsLoading = true;
        try
        {
            do
            {
                _reloadQueued = false;
                await LoadOnceAsync();
            }
            while (_reloadQueued);
        }
        catch (StorageException exception)
        {
            LoadError = $"The topic could not be loaded: {exception.Message}";
        }
        finally
        {
            _reloading = false;
            IsLoading = false;
        }
    }

    // Never navigates: a missing topic shows its message and the Back button.
    private async Task LoadOnceAsync()
    {
        if (TopicId is not { } topicId)
        {
            return;
        }

        WorkspaceOverview overview = await _workspace.GetOverviewAsync(includeArchived: true);
        foreach (ProjectOverview project in overview.Projects)
        {
            if (project.Topics.FirstOrDefault(t => t.Topic.Id == topicId) is { } topic)
            {
                LoadError = null;
                Location = new TopicLocation(project.Project.Id, project.Project.Name, topic.Topic.Id, topic.Topic.Name);
                HasTopic = true;
                await Pane.ShowAsync(project, topic);
                return;
            }
        }

        Location = null;
        HasTopic = false;
        LoadError = "This topic no longer exists.";
    }
}
