using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Reminders;
using Enigma.WorkTracker.Core.Services;

namespace Enigma.WorkTracker.Assistant.Tools;

/// <summary>
/// What the assistant can do with tasks, follow-ups, reminders and tags, independent of the transport that
/// exposes it. Every problem the model can correct is an <see cref="AssistantToolException"/>.
/// </summary>
public interface IAssistantToolService
{
    /// <summary>The tasks the filters select, in the task service's order; open ones unless closed ones are asked.</summary>
    Task<ListResult<TaskDto>> ListTasksAsync(ListTasksArgs args, CancellationToken cancellationToken = default);

    /// <summary>The task with its whole description.</summary>
    Task<TaskDto> GetTaskAsync(string taskId, CancellationToken cancellationToken = default);

    Task<TaskDto> CreateTaskAsync(CreateTaskArgs args, CancellationToken cancellationToken = default);

    Task<TaskDto> UpdateTaskAsync(UpdateTaskArgs args, CancellationToken cancellationToken = default);

    /// <summary>Deletes 1 to <see cref="AssistantToolService.MaxIds"/> tasks; unknown ids are reported, not fatal.</summary>
    Task<DeleteResult> DeleteTasksAsync(IReadOnlyList<string>? ids, CancellationToken cancellationToken = default);

    /// <summary>The follow-ups the filters select, newest first.</summary>
    Task<ListResult<FollowUpDto>> ListFollowUpsAsync(ListFollowUpsArgs args, CancellationToken cancellationToken = default);

    /// <summary>The follow-up with its whole description.</summary>
    Task<FollowUpDto> GetFollowUpAsync(string followUpId, CancellationToken cancellationToken = default);

    Task<FollowUpDto> CreateFollowUpAsync(CreateFollowUpArgs args, CancellationToken cancellationToken = default);

    Task<FollowUpDto> UpdateFollowUpAsync(UpdateFollowUpArgs args, CancellationToken cancellationToken = default);

    /// <summary>Adds a blank line, then <paramref name="markdown"/>, at the end of the description.</summary>
    Task<FollowUpDto> AppendToFollowUpAsync(string followUpId, string markdown, CancellationToken cancellationToken = default);

    /// <summary>Deletes 1 to <see cref="AssistantToolService.MaxIds"/> follow-ups; unknown ids are reported, not fatal.</summary>
    Task<DeleteResult> DeleteFollowUpsAsync(IReadOnlyList<string>? ids, CancellationToken cancellationToken = default);

    /// <summary>What needs attention now, most severe first, narrowed to a project, a topic or a tag.</summary>
    Task<ListResult<ReminderDto>> GetRemindersAsync(string? projectId, string? topicId, string? tag, CancellationToken cancellationToken = default);

    /// <summary>Every tag in use with the number of tasks carrying it, most used first.</summary>
    Task<ListResult<TagDto>> ListTagsAsync(CancellationToken cancellationToken = default);
}

/// <inheritdoc cref="IAssistantToolService"/>
public sealed class AssistantToolService : IAssistantToolService
{
    /// <summary>The most items a list returns.</summary>
    public const int MaxListItems = ToolParsing.MaxListItems;

    /// <summary>The most characters of a description in a list.</summary>
    public const int ListDescriptionLength = ToolParsing.ListDescriptionLength;

    /// <summary>The most follow-ups a list returns with whole descriptions.</summary>
    public const int MaxFullFollowUps = 50;

    /// <summary>The most ids one delete call accepts: a bound on a runaway call.</summary>
    public const int MaxIds = 100;

    private readonly ITaskService _tasks;
    private readonly IFollowUpService _followUps;
    private readonly IReminderService _reminders;
    private readonly IWorkspaceService _workspace;

    public AssistantToolService(ITaskService tasks, IFollowUpService followUps, IReminderService reminders, IWorkspaceService workspace)
    {
        _tasks = tasks;
        _followUps = followUps;
        _reminders = reminders;
        _workspace = workspace;
    }

    public Task<ListResult<TaskDto>> ListTasksAsync(ListTasksArgs args, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(args);
        return ToolParsing.GuardAsync(async () =>
        {
            TaskQuery query = new()
            {
                ProjectId = OptionalId(args.ProjectId, "project"),
                TopicId = OptionalId(args.TopicId, "topic"),
                Status = string.IsNullOrWhiteSpace(args.Status) ? null : ToolParsing.ParseEnum<TaskItemStatus>(args.Status, "status"),
                Priority = string.IsNullOrWhiteSpace(args.Priority) ? null : ToolParsing.ParseEnum<TaskPriority>(args.Priority, "priority"),
                Tag = string.IsNullOrWhiteSpace(args.Tag) ? null : args.Tag,
                Search = string.IsNullOrWhiteSpace(args.Search) ? null : args.Search.Trim(),
                IncludeClosed = args.IncludeClosed,
            };

            IReadOnlyList<TaskItem> tasks = await _tasks.GetAllAsync(query, cancellationToken).ConfigureAwait(false);
            Places places = await LoadPlacesAsync(cancellationToken).ConfigureAwait(false);
            return ToolParsing.ToList(tasks, task => ToDto(task, places, fullDescription: false));
        });
    }

    public Task<TaskDto> GetTaskAsync(string taskId, CancellationToken cancellationToken = default)
        => ToolParsing.GuardAsync(async () =>
        {
            Guid id = ToolParsing.ParseId(taskId, "task");
            TaskItem task = await _tasks.GetAsync(id, cancellationToken).ConfigureAwait(false) ?? throw UnknownTask(id);
            return await ToDtoAsync(task, cancellationToken).ConfigureAwait(false);
        });

    public Task<TaskDto> CreateTaskAsync(CreateTaskArgs args, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(args);
        return ToolParsing.GuardAsync(async () =>
        {
            TaskDraft draft = new()
            {
                TopicId = ToolParsing.ParseId(args.TopicId, "topic"),
                Title = args.Title ?? string.Empty,
                Description = args.Description,
                Status = string.IsNullOrWhiteSpace(args.Status) ? TaskItemStatus.Todo : ToolParsing.ParseEnum<TaskItemStatus>(args.Status, "status"),
                Priority = string.IsNullOrWhiteSpace(args.Priority) ? TaskPriority.Normal : ToolParsing.ParseEnum<TaskPriority>(args.Priority, "priority"),
                Kind = string.IsNullOrWhiteSpace(args.Kind) ? ActivityKind.General : ToolParsing.ParseEnum<ActivityKind>(args.Kind, "kind"),
                Requester = args.Requester,
                DueDate = string.IsNullOrWhiteSpace(args.DueDate) ? null : ToolParsing.ParseDate(args.DueDate, "due date"),
                Tags = args.Tags ?? [],
            };

            TaskItem created = await _tasks.CreateAsync(draft, cancellationToken).ConfigureAwait(false);
            return await ToDtoAsync(created, cancellationToken).ConfigureAwait(false);
        });
    }

    public Task<TaskDto> UpdateTaskAsync(UpdateTaskArgs args, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(args);
        return ToolParsing.GuardAsync(async () =>
        {
            Guid taskId = ToolParsing.ParseId(args.TaskId, "task");
            TaskItem existing = await _tasks.GetAsync(taskId, cancellationToken).ConfigureAwait(false) ?? throw UnknownTask(taskId);
            TaskDraft draft = new()
            {
                TopicId = args.TopicId is null ? existing.TopicId : ToolParsing.ParseId(args.TopicId, "topic"),
                Title = args.Title ?? existing.Title,
                Description = args.Description is null ? existing.Description : ToolParsing.NullIfEmpty(args.Description),
                Status = args.Status is null ? existing.Status : ToolParsing.ParseEnum<TaskItemStatus>(args.Status, "status"),
                Priority = args.Priority is null ? existing.Priority : ToolParsing.ParseEnum<TaskPriority>(args.Priority, "priority"),
                Kind = args.Kind is null ? existing.Kind : ToolParsing.ParseEnum<ActivityKind>(args.Kind, "kind"),
                Requester = args.Requester is null ? existing.Requester : ToolParsing.NullIfEmpty(args.Requester),
                DueDate = args.DueDate is null ? existing.DueDate : args.DueDate.Length == 0 ? null : ToolParsing.ParseDate(args.DueDate, "due date"),
                Tags = args.Tags ?? existing.Tags,
            };

            TaskItem updated = await _tasks.UpdateAsync(taskId, draft, cancellationToken).ConfigureAwait(false);
            return await ToDtoAsync(updated, cancellationToken).ConfigureAwait(false);
        });
    }

    public Task<DeleteResult> DeleteTasksAsync(IReadOnlyList<string>? ids, CancellationToken cancellationToken = default)
        => ToolParsing.GuardAsync(async () =>
        {
            List<Guid> wanted = ParseIds(ids, "task");
            IReadOnlyList<TaskItem> all = await _tasks.GetAllAsync(new TaskQuery { IncludeClosed = true, IncludeArchived = true }, cancellationToken).ConfigureAwait(false);
            Dictionary<Guid, TaskItem> existing = all.ToDictionary(task => task.Id);

            List<Guid> found = [.. wanted.Where(existing.ContainsKey)];
            await _tasks.DeleteManyAsync(found, cancellationToken).ConfigureAwait(false);
            return new DeleteResult(
                [.. found.Select(id => new DeletedItemDto(ToolParsing.Id(id), existing[id].Title))],
                [.. wanted.Where(id => !existing.ContainsKey(id)).Select(ToolParsing.Id)]);
        });

    public Task<ListResult<FollowUpDto>> ListFollowUpsAsync(ListFollowUpsArgs args, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(args);
        return ToolParsing.GuardAsync(async () =>
        {
            FollowUpQuery query = new()
            {
                ProjectId = OptionalId(args.ProjectId, "project"),
                TopicId = OptionalId(args.TopicId, "topic"),
                From = string.IsNullOrWhiteSpace(args.From) ? null : ToolParsing.ParseDate(args.From, "from date"),
                To = string.IsNullOrWhiteSpace(args.To) ? null : ToolParsing.ParseDate(args.To, "to date"),
                Search = string.IsNullOrWhiteSpace(args.Search) ? null : args.Search.Trim(),
            };

            IReadOnlyList<FollowUp> followUps = await _followUps.GetAllAsync(query, cancellationToken).ConfigureAwait(false);
            Places places = await LoadPlacesAsync(cancellationToken).ConfigureAwait(false);
            return args.IncludeDescriptions
                ? ToolParsing.ToList(followUps, followUp => ToDto(followUp, places, fullDescription: true), MaxFullFollowUps)
                : ToolParsing.ToList(followUps, followUp => ToDto(followUp, places, fullDescription: false));
        });
    }

    public Task<FollowUpDto> GetFollowUpAsync(string followUpId, CancellationToken cancellationToken = default)
        => ToolParsing.GuardAsync(async () =>
        {
            Guid id = ToolParsing.ParseId(followUpId, "follow-up");
            FollowUp followUp = await _followUps.GetAsync(id, cancellationToken).ConfigureAwait(false) ?? throw UnknownFollowUp(id);
            return await ToDtoAsync(followUp, fullDescription: true, cancellationToken).ConfigureAwait(false);
        });

    public Task<FollowUpDto> CreateFollowUpAsync(CreateFollowUpArgs args, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(args);
        return ToolParsing.GuardAsync(async () =>
        {
            Guid topicId = ToolParsing.ParseId(args.TopicId, "topic");
            (DateOnly date, TimeOnly? time) = ToolParsing.ParseOccurredAt(args.OccurredAt ?? string.Empty, "date");
            (DateTime occurredAt, FollowUpDatePrecision precision) = FollowUpDate.Compose(date, time, args.Approximate);
            FollowUpDraft draft = new()
            {
                TopicId = topicId,
                OccurredAt = occurredAt,
                Precision = precision,
                Kind = string.IsNullOrWhiteSpace(args.Kind) ? ActivityKind.General : ToolParsing.ParseEnum<ActivityKind>(args.Kind, "kind"),
                Title = args.Title ?? string.Empty,
                Description = args.Description,
            };

            FollowUp created = await _followUps.CreateAsync(draft, cancellationToken).ConfigureAwait(false);
            return await ToDtoAsync(created, fullDescription: false, cancellationToken).ConfigureAwait(false);
        });
    }

    public Task<FollowUpDto> UpdateFollowUpAsync(UpdateFollowUpArgs args, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(args);
        return ToolParsing.GuardAsync(async () =>
        {
            Guid followUpId = ToolParsing.ParseId(args.FollowUpId, "follow-up");
            Guid? topicId = args.TopicId is null ? null : ToolParsing.ParseId(args.TopicId, "topic");
            (DateOnly Date, TimeOnly? Time)? newDate = args.OccurredAt is null ? null : ToolParsing.ParseOccurredAt(args.OccurredAt, "date");
            FollowUp existing = await _followUps.GetAsync(followUpId, cancellationToken).ConfigureAwait(false) ?? throw UnknownFollowUp(followUpId);

            (DateTime occurredAt, FollowUpDatePrecision precision) = NextDate(existing, newDate, args.Approximate);
            FollowUpDraft draft = new()
            {
                TopicId = topicId ?? existing.TopicId,
                OccurredAt = occurredAt,
                Precision = precision,
                Kind = args.Kind is null ? existing.Kind : ToolParsing.ParseEnum<ActivityKind>(args.Kind, "kind"),
                Title = args.Title ?? existing.Title,
                Description = args.Description is null ? existing.Description : ToolParsing.NullIfEmpty(args.Description),
            };

            FollowUp updated = await _followUps.UpdateAsync(followUpId, draft, cancellationToken).ConfigureAwait(false);
            return await ToDtoAsync(updated, fullDescription: false, cancellationToken).ConfigureAwait(false);
        });
    }

    public Task<FollowUpDto> AppendToFollowUpAsync(string followUpId, string markdown, CancellationToken cancellationToken = default)
        => ToolParsing.GuardAsync(async () =>
        {
            Guid id = ToolParsing.ParseId(followUpId, "follow-up");
            FollowUp updated = await _followUps.AppendDescriptionAsync(id, markdown ?? string.Empty, cancellationToken).ConfigureAwait(false);
            return await ToDtoAsync(updated, fullDescription: false, cancellationToken).ConfigureAwait(false);
        });

    public Task<DeleteResult> DeleteFollowUpsAsync(IReadOnlyList<string>? ids, CancellationToken cancellationToken = default)
        => ToolParsing.GuardAsync(async () =>
        {
            List<Guid> wanted = ParseIds(ids, "follow-up");
            IReadOnlyList<FollowUp> all = await _followUps.GetAllAsync(new FollowUpQuery { IncludeArchived = true }, cancellationToken).ConfigureAwait(false);
            Dictionary<Guid, FollowUp> existing = all.ToDictionary(followUp => followUp.Id);

            List<Guid> found = [.. wanted.Where(existing.ContainsKey)];
            await _followUps.DeleteManyAsync(found, cancellationToken).ConfigureAwait(false);
            return new DeleteResult(
                [.. found.Select(id => new DeletedItemDto(ToolParsing.Id(id), existing[id].Title))],
                [.. wanted.Where(id => !existing.ContainsKey(id)).Select(ToolParsing.Id)]);
        });

    public Task<ListResult<ReminderDto>> GetRemindersAsync(string? projectId, string? topicId, string? tag, CancellationToken cancellationToken = default)
        => ToolParsing.GuardAsync(async () =>
        {
            ReminderFilter filter = new()
            {
                ProjectId = OptionalId(projectId, "project"),
                TopicId = OptionalId(topicId, "topic"),
                Tag = tag,
            };

            IReadOnlyList<Reminder> reminders = await _reminders.GetRemindersAsync(filter, cancellationToken).ConfigureAwait(false);
            return ToolParsing.ToList(reminders, reminder => new ReminderDto(
                reminder.Kind.ToString(),
                reminder.Severity.ToString(),
                reminder.Title,
                reminder.Detail,
                ToolParsing.Date(reminder.Date),
                ToolParsing.Id(reminder.TaskId),
                ToolParsing.Id(reminder.TopicId),
                reminder.TopicName,
                ToolParsing.Id(reminder.ProjectId),
                reminder.ProjectName));
        });

    public Task<ListResult<TagDto>> ListTagsAsync(CancellationToken cancellationToken = default)
        => ToolParsing.GuardAsync(async () =>
        {
            IReadOnlyList<TagUsage> tags = await _tasks.GetTagsAsync(cancellationToken).ConfigureAwait(false);
            return ToolParsing.ToList(tags, usage => new TagDto(usage.Tag, usage.Count));
        });

    /// <summary>
    /// A new date recomputes date and precision (<paramref name="approximate"/> absent = false). Without one,
    /// <c>approximate: true</c> makes the kept day approximate, and <c>false</c> turns an approximate day into a
    /// known one; anything else keeps the date as it is.
    /// </summary>
    private static (DateTime OccurredAt, FollowUpDatePrecision Precision) NextDate(FollowUp existing, (DateOnly Date, TimeOnly? Time)? newDate, bool? approximate)
    {
        if (newDate is { } given)
        {
            return FollowUpDate.Compose(given.Date, given.Time, approximate ?? false);
        }

        DateOnly day = DateOnly.FromDateTime(existing.OccurredAt);
        return approximate switch
        {
            true => FollowUpDate.Compose(day, time: null, approximate: true),
            false when existing.Precision == FollowUpDatePrecision.Approximate => FollowUpDate.Compose(day, time: null, approximate: false),
            _ => (existing.OccurredAt, existing.Precision),
        };
    }

    private static List<Guid> ParseIds(IReadOnlyList<string>? ids, string label)
    {
        if (ids is null || ids.Count == 0)
        {
            throw new AssistantToolException($"Give at least one {label} id.");
        }

        if (ids.Count > MaxIds)
        {
            throw new AssistantToolException(string.Create(CultureInfo.InvariantCulture, $"At most {MaxIds} {label} ids per call; split the request."));
        }

        // Every id is checked before anything is deleted: one bad id rejects the whole call.
        return [.. ids.Select(id => ToolParsing.ParseId(id, label)).Distinct()];
    }

    private static Guid? OptionalId(string? value, string label)
        => string.IsNullOrWhiteSpace(value) ? null : ToolParsing.ParseId(value, label);

    private async Task<Places> LoadPlacesAsync(CancellationToken cancellationToken)
    {
        WorkspaceOverview overview = await _workspace.GetOverviewAsync(includeArchived: true, cancellationToken).ConfigureAwait(false);
        Dictionary<Guid, Place> places = [];
        foreach (ProjectOverview project in overview.Projects)
        {
            foreach (TopicOverview topic in project.Topics)
            {
                places[topic.Topic.Id] = new Place(topic.Topic.Name, project.Project.Id, project.Project.Name);
            }
        }

        return new Places(places);
    }

    private async Task<TaskDto> ToDtoAsync(TaskItem task, CancellationToken cancellationToken)
        => ToDto(task, await LoadPlacesAsync(cancellationToken).ConfigureAwait(false), fullDescription: true);

    private async Task<FollowUpDto> ToDtoAsync(FollowUp followUp, bool fullDescription, CancellationToken cancellationToken)
        => ToDto(followUp, await LoadPlacesAsync(cancellationToken).ConfigureAwait(false), fullDescription);

    private static TaskDto ToDto(TaskItem task, Places places, bool fullDescription)
    {
        Place place = places.Of(task.TopicId);
        bool cut = !fullDescription && ToolParsing.IsCut(task.Description);
        return new TaskDto(
            ToolParsing.Id(task.Id),
            task.Title,
            task.Kind.ToString(),
            task.Status.ToString(),
            task.Priority.ToString(),
            task.Requester,
            ToolParsing.Date(task.DueDate),
            task.Tags,
            cut ? ToolParsing.Cut(task.Description) : task.Description,
            cut,
            ToolParsing.Id(task.TopicId),
            place.Topic,
            ToolParsing.Id(place.ProjectId),
            place.Project,
            ToolParsing.Timestamp(task.CreatedAt),
            task.CompletedAt is { } completed ? ToolParsing.Timestamp(completed) : null);
    }

    private static FollowUpDto ToDto(FollowUp followUp, Places places, bool fullDescription)
    {
        Place place = places.Of(followUp.TopicId);
        bool cut = !fullDescription && ToolParsing.IsCut(followUp.Description);
        return new FollowUpDto(
            ToolParsing.Id(followUp.Id),
            followUp.Title,
            followUp.Kind.ToString(),
            ToolParsing.FormatOccurredAt(followUp.OccurredAt, followUp.Precision),
            followUp.Precision.ToString(),
            cut ? ToolParsing.Cut(followUp.Description) : followUp.Description,
            cut,
            ToolParsing.Id(followUp.TopicId),
            place.Topic,
            ToolParsing.Id(place.ProjectId),
            place.Project);
    }

    private static AssistantToolException UnknownTask(Guid id) => new($"No task has the id {id:D}.");

    private static AssistantToolException UnknownFollowUp(Guid id) => new($"No follow-up has the id {id:D}.");

    /// <summary>Where a topic lives: its name and its project.</summary>
    private sealed record Place(string Topic, Guid ProjectId, string Project);

    /// <summary>The place of every topic, read once per call.</summary>
    private sealed record Places(IReadOnlyDictionary<Guid, Place> ByTopic)
    {
        // A topic deleted between the read of an item and the read of the overview leaves empty names.
        public Place Of(Guid topicId) => ByTopic.GetValueOrDefault(topicId) ?? new Place(string.Empty, Guid.Empty, string.Empty);
    }
}
