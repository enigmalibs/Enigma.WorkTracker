using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Core.Reminders;
using Enigma.WorkTracker.Desktop.Navigation;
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
    private readonly ITaskEditorDialog _taskEditor;
    private readonly IPageNavigator _navigator;
    private readonly IUserFeedback _feedback;
    private bool _loadedOnce;
    private bool _isVisible;

    public DashboardPageViewModel(ReminderFeed feed, ITaskEditorDialog taskEditor, IPageNavigator navigator, IUserFeedback feedback)
    {
        _feed = feed;
        _taskEditor = taskEditor;
        _navigator = navigator;
        _feedback = feedback;
        RefreshCommand = new AsyncRelayCommand(ReloadAsync);
        _feed.Invalidated += OnInvalidated;
    }

    public ObservableCollection<ReminderGroupViewModel> Groups { get; } = [];

    public bool IsEmpty { get; private set => SetProperty(ref field, value); }

    /// <summary>Today as a long date in the current culture.</summary>
    public string TodayText { get; private set => SetProperty(ref field, value); } = string.Empty;

    public int OverdueCount { get; private set => SetProperty(ref field, value); }

    public int DueTodayCount { get; private set => SetProperty(ref field, value); }

    public int DueSoonCount { get; private set => SetProperty(ref field, value); }

    public int BlockedCount { get; private set => SetProperty(ref field, value); }

    public bool HasOverdue { get; private set => SetProperty(ref field, value); }

    public AsyncRelayCommand RefreshCommand { get; }

    IAsyncRelayCommand IRefreshablePage.RefreshCommand => RefreshCommand;

    public async Task OnAppearingAsync(object? parameter = null)
    {
        _isVisible = true;
        await ReloadAsync();
    }

    public Task<bool> OnDisappearingAsync()
    {
        _isVisible = false;
        return Task.FromResult(true);
    }

    private async Task ReloadAsync()
    {
        IReadOnlyList<Reminder> reminders;
        try
        {
            reminders = await _feed.LoadAsync();
        }
        catch (Exception exception)
        {
            _feedback.Error($"The reminders could not be loaded: {exception.Message}", exception);
            return;
        }

        TodayText = _feed.Today.ToString("D", CultureInfo.CurrentCulture);

        Groups.Clear();
        foreach (IGrouping<ReminderSeverity, Reminder> group in reminders.GroupBy(reminder => reminder.Severity).OrderBy(group => group.Key))
        {
            Groups.Add(new ReminderGroupViewModel(
                group.Key,
                [.. group.Select(reminder => new ReminderItemViewModel(reminder, OpenAsync, CompleteAsync, OpenTopic))]));
        }

        IsEmpty = reminders.Count == 0;
        OverdueCount = reminders.Count(reminder => reminder.Kind == ReminderKind.TaskOverdue);
        DueTodayCount = reminders.Count(reminder => reminder.Kind == ReminderKind.TaskDueToday);
        DueSoonCount = reminders.Count(reminder => reminder.Kind == ReminderKind.TaskDueSoon);
        BlockedCount = reminders.Count(reminder => reminder.Kind == ReminderKind.TaskBlocked);
        HasOverdue = OverdueCount > 0;

        if (!_loadedOnce)
        {
            _loadedOnce = true;
            if (OverdueCount > 0)
            {
                _feedback.Warning(OverdueCount == 1
                    ? "1 overdue item needs your attention."
                    : $"{OverdueCount} overdue items need your attention.");
            }
        }
    }

    private Task OpenAsync(Reminder reminder) => _taskEditor.ShowEditAsync(reminder.TaskId);

    private async Task CompleteAsync(Reminder reminder)
    {
        try
        {
            await _feed.CompleteTaskAsync(reminder.TaskId);
            _feedback.Success("Task marked as done.");
        }
        catch (Exception exception)
        {
            _feedback.Error($"The task could not be completed: {exception.Message}", exception);
        }
    }

    private void OpenTopic(Reminder reminder) => _navigator.OpenTopic(reminder.TopicId);

    // While hidden nothing is reloaded: the page reloads every time it appears.
    private void OnInvalidated(object? sender, EventArgs e)
    {
        if (_isVisible)
        {
            _ = ReloadAsync();
        }
    }
}
