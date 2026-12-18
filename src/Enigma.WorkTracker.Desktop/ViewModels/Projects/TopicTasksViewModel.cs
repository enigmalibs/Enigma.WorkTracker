using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Data;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.WorkTracker.Desktop.ViewModels.Tasks;

namespace Enigma.WorkTracker.Desktop.ViewModels.Projects;

/// <summary>The tasks of a topic: its tasks in the service's order, searched and filtered here.</summary>
public sealed class TopicTasksViewModel : ObservableObject
{
    private readonly ITaskService _tasks;
    private readonly IPageNavigator _navigator;
    private readonly IUserFeedback _feedback;
    private readonly TimeProvider _time;
    private readonly TaskRowActions _actions;
    private string _searchTerm = string.Empty;
    private int _loadVersion;

    public TopicTasksViewModel(ITaskService tasks, IPageNavigator navigator, IUserFeedback feedback, TimeProvider time)
    {
        _tasks = tasks;
        _navigator = navigator;
        _feedback = feedback;
        _time = time;
        _actions = new TaskRowActions(OnEditAsync, OnSetStatusAsync, OnDeleteAsync);

        // Before Source: the wrapper reads the Filter event once, while Source is being assigned.
        TasksView.Filter += OnFilter;
        TasksView.Source = Rows;
        if (TasksView.View is { } view)
        {
            view.CollectionChanged += OnViewChanged;
        }

        NewTaskCommand = new AsyncRelayCommand(OnNewTaskAsync, () => TopicId is not null);
    }

    public ObservableCollection<TaskRowViewModel> Rows { get; } = [];

    public CollectionViewSource TasksView { get; } = new();

    /// <summary>The topic shown; <see langword="null"/> before the first load.</summary>
    public Guid? TopicId { get; private set; }

    /// <summary>Matched, ignoring case, against the title, the requester and the tags.</summary>
    public string SearchText
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                _searchTerm = (value ?? string.Empty).Trim().ToLowerInvariant();
                RefreshView();
            }
        }
    } = string.Empty;

    /// <summary>Done and cancelled tasks are listed only when checked.</summary>
    public bool ShowClosed
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                RefreshView();
            }
        }
    }

    /// <summary>"3 tasks": the tasks listed.</summary>
    public string CountText { get; private set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>Nothing is listed.</summary>
    public bool IsEmpty
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(ShowsNoMatch));
            }
        }
    }

    /// <summary>The topic has no task at all: "No task in this topic".</summary>
    public bool HasNoTask
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(ShowsNoMatch));
            }
        }
    }

    /// <summary>Tasks exist but the search or "Show closed" hides them all: "No task matches".</summary>
    public bool ShowsNoMatch => IsEmpty && !HasNoTask;

    public AsyncRelayCommand NewTaskCommand { get; }

    /// <summary>Lists the tasks of <paramref name="topicId"/>; a newer load started meanwhile wins.</summary>
    public async Task LoadAsync(Guid topicId)
    {
        int version = ++_loadVersion;
        if (TopicId != topicId)
        {
            TopicId = topicId;
            NewTaskCommand.NotifyCanExecuteChanged();
        }

        IReadOnlyList<TaskItem> tasks;
        try
        {
            tasks = await _tasks.GetAllAsync(new TaskQuery { TopicId = topicId, IncludeClosed = true });
        }
        catch (StorageException exception)
        {
            _feedback.Error($"The tasks could not be loaded: {exception.Message}", exception);
            return;
        }

        if (version != _loadVersion)
        {
            return;
        }

        DateOnly today = DateOnly.FromDateTime(_time.GetLocalNow().DateTime);
        using (TasksView.View?.DeferRefresh())
        {
            Rows.Clear();
            foreach (TaskItem task in tasks)
            {
                Rows.Add(new TaskRowViewModel(task, today, _actions));
            }
        }

        HasNoTask = Rows.Count == 0;
        UpdateCounts();
    }

    private async Task OnNewTaskAsync()
    {
        if (TopicId is { } topicId)
        {
            // The topic page reloads when the editor returns to it.
            await _navigator.OpenTaskEditorAsync(new TaskEditorRequest(topicId, null, EditorOrigin.Topic));
        }
    }

    private Task OnEditAsync(Guid taskId)
        => TopicId is { } topicId
            ? _navigator.OpenTaskEditorAsync(new TaskEditorRequest(topicId, taskId, EditorOrigin.Topic))
            : Task.CompletedTask;

    private async Task OnSetStatusAsync(Guid taskId, TaskItemStatus status)
    {
        try
        {
            await _tasks.SetStatusAsync(taskId, status);
        }
        catch (Exception exception) when (exception is DomainValidationException or KeyNotFoundException or StorageException)
        {
            _feedback.Error($"The status could not be changed: {exception.Message}", exception);
        }
    }

    private async Task OnDeleteAsync(TaskRowViewModel row)
    {
        if (!await _feedback.ConfirmAsync("Delete task", $"Delete task \"{row.Title}\"? This cannot be undone.", "Delete"))
        {
            return;
        }

        try
        {
            await _tasks.DeleteAsync(row.Id);
        }
        catch (Exception exception) when (exception is KeyNotFoundException or StorageException)
        {
            _feedback.Error($"The task could not be deleted: {exception.Message}", exception);
        }
    }

    private void RefreshView() => TasksView.View?.Refresh();

    private void OnViewChanged(object? sender, NotifyCollectionChangedEventArgs e) => UpdateCounts();

    private void UpdateCounts()
    {
        int count = TasksView.View?.Count ?? 0;
        CountText = count == 1 ? "1 task" : string.Create(CultureInfo.CurrentCulture, $"{count} tasks");
        IsEmpty = count == 0;
    }

    private void OnFilter(object? sender, FilterEventArgs e)
        => e.Accepted = e.Item is TaskRowViewModel row
            && (ShowClosed || !row.IsClosed)
            && (_searchTerm.Length == 0 || row.SearchText.Contains(_searchTerm, StringComparison.Ordinal));
}
