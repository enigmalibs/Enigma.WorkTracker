using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Core.Reminders;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.Presentation;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.ViewModels.Dashboard;

namespace Enigma.WorkTracker.Desktop.ViewModels.Pages;

/// <summary>
/// The start page: the reminders computed by the engine, grouped by severity and counted. It holds no rule
/// of its own.
/// </summary>
public sealed class DashboardPageViewModel : ObservableObject, INavigationViewModel, IRefreshablePage
{
    private readonly ReminderFeed _feed;
    private readonly IPageNavigator _navigator;
    private readonly IUserFeedback _feedback;
    private IReadOnlyList<Reminder> _unfiltered = [];
    private bool _isVisible;
    private CancellationTokenSource? _loading;
    private bool _updatingOptions;

    public DashboardPageViewModel(ReminderFeed feed, IPageNavigator navigator, AssistantLauncher assistant, IUserFeedback feedback)
    {
        _feed = feed;
        _navigator = navigator;
        _feedback = feedback;
        RefreshCommand = new AsyncRelayCommand(ReloadAsync);
        AskAssistantCommand = new RelayCommand(() => assistant.Open("What should I focus on today?"));
        ClearFiltersCommand = new RelayCommand(ClearFilters);
        ProjectOptions = [AllProjects];
        TopicOptions = [AllTopics];
        TagOptions = [AllTags];

        // Nothing is applied before the first load: an empty list would read "Nothing needs your attention".
        _updatingOptions = true;
        SelectedProject = AllProjects;
        SelectedTopic = AllTopics;
        SelectedTag = AllTags;
        _updatingOptions = false;
        _feed.Invalidated += OnInvalidated;
    }

    private static EditorOption<Guid?> AllProjects { get; } = new(null, "All projects");

    private static EditorOption<Guid?> AllTopics { get; } = new(null, "All topics");

    private static EditorOption<string?> AllTags { get; } = new(null, "All tags");

    public ObservableCollection<ReminderGroupViewModel> Groups { get; } = [];

    /// <summary>"All projects", then the projects of the loaded reminders, by name.</summary>
    public ObservableCollection<EditorOption<Guid?>> ProjectOptions { get; }

    /// <summary>"All topics", then the topics of the selected project, by name; only "All topics" without a project.</summary>
    public ObservableCollection<EditorOption<Guid?>> TopicOptions { get; }

    /// <summary>"All tags", then the tags of the loaded reminders, alphabetically.</summary>
    public ObservableCollection<EditorOption<string?>> TagOptions { get; }

    /// <summary>Another project resets the topic.</summary>
    public EditorOption<Guid?>? SelectedProject
    {
        get;
        set
        {
            if (!SetProperty(ref field, value))
            {
                return;
            }

            OnPropertyChanged(nameof(IsTopicFilterEnabled));
            if (!_updatingOptions)
            {
                RebuildTopicOptions(keepTopic: null);
                ApplyFilter();
            }
        }
    }

    public EditorOption<Guid?>? SelectedTopic
    {
        get;
        set
        {
            if (SetProperty(ref field, value) && !_updatingOptions)
            {
                ApplyFilter();
            }
        }
    }

    public EditorOption<string?>? SelectedTag
    {
        get;
        set
        {
            if (SetProperty(ref field, value) && !_updatingOptions)
            {
                ApplyFilter();
            }
        }
    }

    /// <summary>A topic is chosen within a project only.</summary>
    public bool IsTopicFilterEnabled => SelectedProject?.Value is not null;

    /// <summary>A project, a topic or a tag narrows the list.</summary>
    public bool HasFilter { get; private set => SetProperty(ref field, value); }

    public RelayCommand ClearFiltersCommand { get; }

    /// <summary>Nothing needs attention at all.</summary>
    public bool IsEmpty { get; private set => SetProperty(ref field, value); }

    /// <summary>Reminders exist, but none matches the filter.</summary>
    public bool ShowsNoMatch { get; private set => SetProperty(ref field, value); }

    /// <summary>Reminders are listed.</summary>
    public bool HasReminders { get; private set => SetProperty(ref field, value); }

    /// <summary>Today as a long date in the current culture.</summary>
    public string TodayText { get; private set => SetProperty(ref field, value); } = string.Empty;

    public int OverdueCount { get; private set => SetProperty(ref field, value); }

    public int DueTodayCount { get; private set => SetProperty(ref field, value); }

    public int DueSoonCount { get; private set => SetProperty(ref field, value); }

    public int BlockedCount { get; private set => SetProperty(ref field, value); }

    public bool HasOverdue { get; private set => SetProperty(ref field, value); }

    public AsyncRelayCommand RefreshCommand { get; }

    /// <summary>Opens the assistant panel with "What should I focus on today?" suggested in its input box, ready to send.</summary>
    public RelayCommand AskAssistantCommand { get; }

    IAsyncRelayCommand IRefreshablePage.RefreshCommand => RefreshCommand;

    public async Task OnAppearingAsync(object? parameter = null)
    {
        _isVisible = true;
        await ReloadAsync();
    }

    public Task<bool> OnDisappearingAsync()
    {
        _isVisible = false;
        _loading?.Cancel();
        return Task.FromResult(true);
    }

    /// <summary>Loads the reminders; it stops when the page is left, or when a newer load starts.</summary>
    private async Task ReloadAsync()
    {
        _loading?.Cancel();
        using CancellationTokenSource loading = new();
        _loading = loading;
        IReadOnlyList<Reminder> reminders;
        try
        {
            reminders = await _feed.LoadAsync(loading.Token);
            loading.Token.ThrowIfCancellationRequested();
        }
        catch (OperationCanceledException) when (loading.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception)
        {
            _feedback.Error("The reminders could not be loaded", exception);
            return;
        }
        finally
        {
            if (ReferenceEquals(_loading, loading))
            {
                _loading = null;
            }
        }

        TodayText = _feed.Today.ToString("D", CultureInfo.CurrentCulture);
        _unfiltered = reminders;
        RebuildOptions();
        ApplyFilter();
    }

    /// <summary>Tiles and groups of the reminders the filter keeps; the engine's filter is the only one.</summary>
    private void ApplyFilter()
    {
        ReminderFilter filter = new()
        {
            ProjectId = SelectedProject?.Value,
            TopicId = SelectedTopic?.Value,
            Tag = SelectedTag?.Value,
        };
        IReadOnlyList<Reminder> reminders = filter.Apply(_unfiltered);

        Groups.Clear();
        foreach (IGrouping<ReminderSeverity, Reminder> group in reminders.GroupBy(reminder => reminder.Severity).OrderBy(group => group.Key))
        {
            Groups.Add(new ReminderGroupViewModel(
                group.Key,
                [.. group.Select(reminder => new ReminderItemViewModel(reminder, OpenAsync, CompleteAsync, OpenTopic))]));
        }

        HasFilter = filter.ProjectId is not null || filter.TopicId is not null || filter.Tag is not null;
        IsEmpty = _unfiltered.Count == 0;
        ShowsNoMatch = !IsEmpty && reminders.Count == 0;
        HasReminders = reminders.Count > 0;
        OverdueCount = reminders.Count(reminder => reminder.Kind == ReminderKind.TaskOverdue);
        DueTodayCount = reminders.Count(reminder => reminder.Kind == ReminderKind.TaskDueToday);
        DueSoonCount = reminders.Count(reminder => reminder.Kind == ReminderKind.TaskDueSoon);
        BlockedCount = reminders.Count(reminder => reminder.Kind == ReminderKind.TaskBlocked);
        HasOverdue = OverdueCount > 0;
    }

    /// <summary>Rebuilds the three lists from the loaded reminders, keeping each choice still offered.</summary>
    private void RebuildOptions()
    {
        Guid? project = SelectedProject?.Value;
        Guid? topic = SelectedTopic?.Value;
        string? tag = SelectedTag?.Value;

        _updatingOptions = true;
        try
        {
            ProjectOptions.Clear();
            ProjectOptions.Add(AllProjects);
            foreach ((Guid id, string name) in _unfiltered
                .Select(reminder => (reminder.ProjectId, reminder.ProjectName))
                .Distinct()
                .OrderBy(entry => entry.ProjectName, StringComparer.CurrentCultureIgnoreCase))
            {
                ProjectOptions.Add(new EditorOption<Guid?>(id, name));
            }

            TagOptions.Clear();
            TagOptions.Add(AllTags);
            foreach (string value in _unfiltered.SelectMany(reminder => reminder.Tags).Distinct(StringComparer.Ordinal).Order(StringComparer.CurrentCultureIgnoreCase))
            {
                TagOptions.Add(new EditorOption<string?>(value, value));
            }

            SelectedProject = ProjectOptions.FirstOrDefault(option => option.Value == project) ?? AllProjects;
            SelectedTag = TagOptions.FirstOrDefault(option => option.Value == tag) ?? AllTags;
        }
        finally
        {
            _updatingOptions = false;
        }

        RebuildTopicOptions(topic);
    }

    /// <summary>"All topics", then the topics of the selected project; selects <paramref name="keepTopic"/> when offered.</summary>
    private void RebuildTopicOptions(Guid? keepTopic)
    {
        _updatingOptions = true;
        try
        {
            TopicOptions.Clear();
            TopicOptions.Add(AllTopics);
            if (SelectedProject?.Value is { } projectId)
            {
                foreach ((Guid id, string name) in _unfiltered
                    .Where(reminder => reminder.ProjectId == projectId)
                    .Select(reminder => (reminder.TopicId, reminder.TopicName))
                    .Distinct()
                    .OrderBy(entry => entry.TopicName, StringComparer.CurrentCultureIgnoreCase))
                {
                    TopicOptions.Add(new EditorOption<Guid?>(id, name));
                }
            }

            SelectedTopic = TopicOptions.FirstOrDefault(option => option.Value == keepTopic) ?? AllTopics;
        }
        finally
        {
            _updatingOptions = false;
        }
    }

    private void ClearFilters()
    {
        _updatingOptions = true;
        try
        {
            SelectedProject = AllProjects;
            SelectedTag = AllTags;
        }
        finally
        {
            _updatingOptions = false;
        }

        RebuildTopicOptions(keepTopic: null);
        ApplyFilter();
    }

    private Task OpenAsync(Reminder reminder)
        => _navigator.OpenTaskEditorAsync(new TaskEditorRequest(reminder.TopicId, reminder.TaskId, EditorOrigin.Dashboard));

    private async Task CompleteAsync(Reminder reminder)
    {
        try
        {
            await _feed.CompleteTaskAsync(reminder.TaskId);
            _feedback.Success("Task marked as done.");
        }
        catch (Exception exception)
        {
            _feedback.Error("The task could not be completed", exception);
        }
    }

    private void OpenTopic(Reminder reminder) => _navigator.OpenTopic(reminder.TopicId);

    // While hidden nothing is reloaded: the page reloads every time it appears.
    private void OnInvalidated(object? sender, EventArgs e)
    {
        if (_isVisible)
        {
            ReloadAsync().Observe(_feedback, "The reminders could not be shown");
        }
    }
}
