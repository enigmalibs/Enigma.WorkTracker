using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Desktop.Presentation;

namespace Enigma.WorkTracker.Desktop.ViewModels.Tasks;

/// <summary>The form of the task dialog: one task's values, validated as they are typed.</summary>
public sealed class TaskEditorViewModel : ObservableValidator
{
    private const int MaxTagSuggestions = 12;

    private readonly IWorkspaceService _workspace;
    private readonly ITaskService _tasks;

    public TaskEditorViewModel(IWorkspaceService workspace, ITaskService tasks)
    {
        _workspace = workspace;
        _tasks = tasks;
        Statuses = Enum.GetValues<TaskItemStatus>().Select(status => new EditorOption<TaskItemStatus>(status, DisplayText.Label(status))).ToList();
        Priorities = Enum.GetValues<TaskPriority>().Select(priority => new EditorOption<TaskPriority>(priority, DisplayText.Label(priority))).ToList();
        SelectedStatus = Statuses.First(option => option.Value == TaskItemStatus.Todo);
        SelectedPriority = Priorities.First(option => option.Value == TaskPriority.Normal);
        ClearDueDateCommand = new RelayCommand(() => DueDate = null);
    }

    [Required(ErrorMessage = "The title is required.")]
    [MaxLength(200, ErrorMessage = "The title must be at most 200 characters.")]
    public string Title
    {
        get;
        set
        {
            if (SetProperty(ref field, value, true))
            {
                OnPropertyChanged(nameof(IsValid));
            }
        }
    } = string.Empty;

    public string Description { get; set => SetProperty(ref field, value); } = string.Empty;

    public IReadOnlyList<EditorOption<TaskItemStatus>> Statuses { get; }

    public EditorOption<TaskItemStatus>? SelectedStatus { get; set => SetProperty(ref field, value); }

    public IReadOnlyList<EditorOption<TaskPriority>> Priorities { get; }

    public EditorOption<TaskPriority>? SelectedPriority { get; set => SetProperty(ref field, value); }

    /// <summary>"Project › Topic" for every active topic, plus the task's own topic when it is archived.</summary>
    public IReadOnlyList<EditorOption<Guid>> Topics { get; private set => SetProperty(ref field, value); } = [];

    /// <summary>Another topic moves the task.</summary>
    public EditorOption<Guid>? SelectedTopic
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(IsValid));
            }
        }
    }

    /// <summary>The tags, separated by commas, as typed.</summary>
    public string TagsText
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                UpdateChosenSuggestions();
            }
        }
    } = string.Empty;

    /// <summary>The most used tags, most used first.</summary>
    public IReadOnlyList<TagSuggestionViewModel> TagSuggestions { get; private set => SetProperty(ref field, value); } = [];

    public string Requester { get; set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>A <see cref="DateTime"/> for <c>CalendarDatePicker.SelectedDate</c>.</summary>
    public DateTime? DueDate { get; set => SetProperty(ref field, value); }

    public RelayCommand ClearDueDateCommand { get; }

    /// <summary>Why the service refused the last save; shown above the fields when the dialog opens again.</summary>
    public string? Error
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError => Error is not null;

    /// <summary>No validation error, a non-blank title and a topic.</summary>
    public bool IsValid => !HasErrors && !string.IsNullOrWhiteSpace(Title) && SelectedTopic is not null;

    /// <summary><see langword="true"/> when an existing task is edited.</summary>
    public bool IsExisting { get; private set; }

    /// <summary>Loads the option lists, then copies <paramref name="existing"/>, else starts a task in <paramref name="topicId"/>.</summary>
    public async Task InitializeAsync(TaskItem? existing, Guid topicId, CancellationToken cancellationToken = default)
    {
        IsExisting = existing is not null;
        Guid currentTopic = existing?.TopicId ?? topicId;

        WorkspaceOverview overview = await _workspace.GetOverviewAsync(includeArchived: true, cancellationToken);
        IReadOnlyList<TagUsage> tags = await _tasks.GetTagsAsync(cancellationToken);

        // Archived topics, and topics of archived projects, are offered only when they are the current value.
        Topics =
        [
            .. overview.Projects.SelectMany(project => project.Topics
                .Where(topic => (!project.Project.IsArchived && !topic.Topic.IsArchived) || topic.Topic.Id == currentTopic)
                .Select(topic => new EditorOption<Guid>(
                    topic.Topic.Id,
                    project.Project.IsArchived || topic.Topic.IsArchived
                        ? $"{project.Project.Name} › {topic.Topic.Name} (archived)"
                        : $"{project.Project.Name} › {topic.Topic.Name}"))),
        ];
        TagSuggestions = [.. tags.Take(MaxTagSuggestions).Select(usage => new TagSuggestionViewModel(usage.Tag, ToggleTag))];

        SelectedTopic = Topics.FirstOrDefault(option => option.Value == currentTopic);
        if (existing is null)
        {
            return;
        }

        Title = existing.Title;
        Description = existing.Description ?? string.Empty;
        SelectedStatus = Statuses.First(option => option.Value == existing.Status);
        SelectedPriority = Priorities.First(option => option.Value == existing.Priority);
        TagsText = string.Join(", ", existing.Tags);
        Requester = existing.Requester ?? string.Empty;
        DueDate = existing.DueDate?.ToDateTime(TimeOnly.MinValue);
    }

    /// <summary>The form's values; the service trims, normalizes and validates them, tags included.</summary>
    public TaskDraft ToDraft() => new()
    {
        TopicId = SelectedTopic?.Value ?? Guid.Empty,
        Title = Title,
        Description = string.IsNullOrWhiteSpace(Description) ? null : Description,
        Status = SelectedStatus?.Value ?? TaskItemStatus.Todo,
        Priority = SelectedPriority?.Value ?? TaskPriority.Normal,
        Requester = string.IsNullOrWhiteSpace(Requester) ? null : Requester,
        DueDate = DueDate is { } due ? DateOnly.FromDateTime(due) : null,
        Tags = TagsText.Split(','),
    };

    /// <summary>The entries of the tags box, for matching the suggestions only: the draft keeps the text as typed.</summary>
    private List<string> TypedTags()
        => [.. TagsText.Split(',').Select(tag => tag.Trim()).Where(tag => tag.Length > 0)];

    private void ToggleTag(string tag)
    {
        List<string> typed = TypedTags();
        if (typed.RemoveAll(entry => string.Equals(entry, tag, StringComparison.OrdinalIgnoreCase)) == 0)
        {
            typed.Add(tag);
        }

        TagsText = string.Join(", ", typed);
    }

    private void UpdateChosenSuggestions()
    {
        HashSet<string> typed = new(TypedTags(), StringComparer.OrdinalIgnoreCase);
        foreach (TagSuggestionViewModel suggestion in TagSuggestions)
        {
            suggestion.IsChosen = typed.Contains(suggestion.Tag);
        }
    }
}
