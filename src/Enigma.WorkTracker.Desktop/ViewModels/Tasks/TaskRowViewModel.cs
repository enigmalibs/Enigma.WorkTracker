using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Desktop.Presentation;

namespace Enigma.WorkTracker.Desktop.ViewModels.Tasks;

/// <summary>What a task row asks its list to do.</summary>
public sealed record TaskRowActions(
    Func<Guid, Task> Edit,
    Func<Guid, TaskItemStatus, Task> SetStatus,
    Func<TaskRowViewModel, Task> Delete);

/// <summary>One row of the task list: display values and sort keys computed once from the task.</summary>
public sealed class TaskRowViewModel : ObservableObject
{
    public TaskRowViewModel(TaskItem task, DateOnly today, TaskRowActions actions)
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentNullException.ThrowIfNull(actions);
        EditCommand = new AsyncRelayCommand(() => actions.Edit(Id));
        SetStatusCommand = new AsyncRelayCommand<TaskItemStatus?>(
            status => status is { } value ? actions.SetStatus(Id, value) : Task.CompletedTask,
            status => status is { } value && value != Status);
        DeleteCommand = new AsyncRelayCommand(() => actions.Delete(this));

        Id = task.Id;
        Title = task.Title;
        KindGeometry = KindIcons.GeometryOf(task.Kind);
        KindLabel = DisplayText.Label(task.Kind);
        Status = task.Status;
        StatusLabel = DisplayText.Label(task.Status);
        StatusOrder = (int)task.Status;
        Priority = task.Priority;
        PriorityLabel = DisplayText.Label(task.Priority);
        PriorityOrder = (int)TaskPriority.Urgent - (int)task.Priority;
        Requester = task.Requester;
        DueDate = task.DueDate;
        DueLabel = DisplayText.DueLabel(task.DueDate, today);
        DueSortKey = task.DueDate is { } due ? due.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "9999-12-31";
        IsClosed = task.Status.IsClosed();
        IsOverdue = task.DueDate is { } dueDate && dueDate < today && !IsClosed;
        IsHighPriority = task.Priority is TaskPriority.High or TaskPriority.Urgent;
        Tags = task.Tags;
        SearchText = string.Join('\n', [task.Title, KindLabel, task.Requester ?? string.Empty, .. task.Tags]).ToLowerInvariant();
    }

    public Guid Id { get; }

    public string Title { get; }

    /// <summary>The kind's icon, for the card's <c>IconData</c>.</summary>
    public Geometry KindGeometry { get; }

    public string KindLabel { get; }

    /// <summary>"Kind: Title", for screen readers: the icon alone says nothing.</summary>
    public string AutomationName => $"{KindLabel}: {Title}";

    public TaskItemStatus Status { get; }

    public string StatusLabel { get; }

    public int StatusOrder { get; }

    public TaskPriority Priority { get; }

    public string PriorityLabel { get; }

    /// <summary>0 for <see cref="TaskPriority.Urgent"/>, so an ascending sort puts it first.</summary>
    public int PriorityOrder { get; }

    public string? Requester { get; }

    public bool HasRequester => !string.IsNullOrWhiteSpace(Requester);

    public DateOnly? DueDate { get; }

    public bool HasDueDate => DueDate is not null;

    public string DueLabel { get; }

    public string DueSortKey { get; }

    public bool IsOverdue { get; }

    public bool IsClosed { get; }

    public bool IsHighPriority { get; }

    public IReadOnlyList<string> Tags { get; }

    public bool HasTags => Tags.Count > 0;

    /// <summary>Title, requester and tags, lower-cased.</summary>
    public string SearchText { get; }

    public AsyncRelayCommand EditCommand { get; }

    /// <summary>Sets another status; the current one cannot be chosen.</summary>
    public AsyncRelayCommand<TaskItemStatus?> SetStatusCommand { get; }

    public AsyncRelayCommand DeleteCommand { get; }
}
