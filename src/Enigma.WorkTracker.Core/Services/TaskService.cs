using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Storage;

namespace Enigma.WorkTracker.Core.Services;

/// <summary>Reads, validates and changes tasks.</summary>
public interface ITaskService
{
    /// <summary>
    /// The tasks <paramref name="query"/> selects (a null query is <c>new TaskQuery()</c>): open before closed, then
    /// by due date (none last), priority from urgent to low, and title.
    /// </summary>
    Task<IReadOnlyList<TaskItem>> GetAllAsync(TaskQuery? query = null, CancellationToken cancellationToken = default);

    Task<TaskItem?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TaskItem> CreateAsync(TaskDraft draft, CancellationToken cancellationToken = default);

    /// <summary>Replaces the editable fields; another <see cref="TaskDraft.TopicId"/> moves the task.</summary>
    Task<TaskItem> UpdateAsync(Guid id, TaskDraft draft, CancellationToken cancellationToken = default);

    Task<TaskItem> SetStatusAsync(Guid id, TaskItemStatus status, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes every task of <paramref name="ids"/> that exists; unknown ids and duplicates are ignored.
    /// Returns how many tasks were deleted.
    /// </summary>
    Task<int> DeleteManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

    /// <summary>Every tag in use, with the number of tasks carrying it, most used first, then by tag.</summary>
    Task<IReadOnlyList<TagUsage>> GetTagsAsync(CancellationToken cancellationToken = default);
}

/// <summary>Default <see cref="ITaskService"/>.</summary>
public sealed class TaskService : ITaskService
{
    private readonly IWorkTrackerStore _store;
    private readonly IDataChangeNotifier _notifier;
    private readonly TimeProvider _time;
    private readonly DataWriteLock _writeLock;

    public TaskService(IWorkTrackerStore store, IDataChangeNotifier notifier, TimeProvider time, DataWriteLock writeLock)
    {
        _store = store;
        _notifier = notifier;
        _time = time;
        _writeLock = writeLock;
    }

    public async Task<IReadOnlyList<TaskItem>> GetAllAsync(TaskQuery? query = null, CancellationToken cancellationToken = default)
    {
        query ??= new TaskQuery();
        IReadOnlyList<TaskItem> tasks = await _store.Tasks.GetAllAsync(cancellationToken).ConfigureAwait(false);
        IReadOnlyList<Topic> topics = await _store.Topics.GetAllAsync(cancellationToken).ConfigureAwait(false);
        IReadOnlyList<Project> projects = await _store.Projects.GetAllAsync(cancellationToken).ConfigureAwait(false);
        TopicIndex index = new(topics, projects);

        string? tag = DomainRules.TrimToNull(query.Tag)?.ToLowerInvariant();
        string? search = DomainRules.TrimToNull(query.Search);
        bool includeClosed = query.IncludeClosed || query.Status is not null;
        bool includeArchived = query.IncludeArchived || query.TopicId is not null;

        return
        [
            .. tasks
                .Where(t => query.TopicId is not { } topicId || t.TopicId == topicId)
                .Where(t => query.ProjectId is not { } projectId || index.ProjectIdOf(t.TopicId) == projectId)
                .Where(t => query.Status is not { } status || t.Status == status)
                .Where(t => query.Priority is not { } priority || t.Priority == priority)
                .Where(t => tag is null || t.Tags.Contains(tag, StringComparer.Ordinal))
                .Where(t => search is null || Matches(t, search))
                .Where(t => includeClosed || !t.Status.IsClosed())
                .Where(t => includeArchived || !index.IsUnderArchived(t.TopicId))
                .OrderBy(t => t.Status.IsClosed())
                .ThenBy(t => t.DueDate is null)
                .ThenBy(t => t.DueDate)
                .ThenByDescending(t => t.Priority)
                .ThenBy(t => t.Title, StringComparer.CurrentCultureIgnoreCase),
        ];
    }

    public Task<TaskItem?> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => _store.Tasks.GetAsync(id, cancellationToken);

    public async Task<TaskItem> CreateAsync(TaskDraft draft, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);

        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        TaskItem task;
        try
        {
            TaskDraft clean = await ValidateAsync(draft, cancellationToken).ConfigureAwait(false);
            DateTimeOffset now = _time.GetUtcNow();
            task = new TaskItem
            {
                Id = EntityId.New(now),
                TopicId = clean.TopicId,
                Title = clean.Title,
                Description = clean.Description,
                Status = clean.Status,
                Priority = clean.Priority,
                Kind = clean.Kind,
                Requester = clean.Requester,
                DueDate = clean.DueDate,
                Tags = clean.Tags,
                CreatedAt = now,
                UpdatedAt = now,
                CompletedAt = clean.Status == TaskItemStatus.Done ? now : null,
            };
            await _store.Tasks.InsertAsync(task, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }

        _notifier.Notify(DataEntityKind.Task, DataChangeKind.Created, task.Id);
        return task;
    }

    public async Task<TaskItem> UpdateAsync(Guid id, TaskDraft draft, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);

        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        TaskItem updated;
        try
        {
            TaskItem existing = await GetExistingAsync(id, cancellationToken).ConfigureAwait(false);
            TaskDraft clean = await ValidateAsync(draft, cancellationToken).ConfigureAwait(false);
            DateTimeOffset now = _time.GetUtcNow();
            updated = existing with
            {
                TopicId = clean.TopicId,
                Title = clean.Title,
                Description = clean.Description,
                Status = clean.Status,
                Priority = clean.Priority,
                Kind = clean.Kind,
                Requester = clean.Requester,
                DueDate = clean.DueDate,
                Tags = clean.Tags,
                UpdatedAt = now,
                CompletedAt = NextCompletedAt(existing, clean.Status, now),
            };
            await SaveAsync(updated, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }

        _notifier.Notify(DataEntityKind.Task, DataChangeKind.Updated, id);
        return updated;
    }

    public async Task<TaskItem> SetStatusAsync(Guid id, TaskItemStatus status, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(status))
        {
            throw new DomainValidationException("The status is not valid.");
        }

        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        TaskItem updated;
        try
        {
            TaskItem existing = await GetExistingAsync(id, cancellationToken).ConfigureAwait(false);
            DateTimeOffset now = _time.GetUtcNow();
            updated = existing with
            {
                Status = status,
                UpdatedAt = now,
                CompletedAt = NextCompletedAt(existing, status, now),
            };
            await SaveAsync(updated, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
        }

        _notifier.Notify(DataEntityKind.Task, DataChangeKind.Updated, id);
        return updated;
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!await _store.Tasks.DeleteAsync(id, cancellationToken).ConfigureAwait(false))
            {
                throw UnknownTask(id);
            }
        }
        finally
        {
            _writeLock.Release();
        }

        _notifier.Notify(DataEntityKind.Task, DataChangeKind.Deleted, id);
    }

    public async Task<int> DeleteManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);
        if (ids.Count == 0)
        {
            return 0;
        }

        List<Guid> deleted = [];
        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            foreach (Guid id in ids.Distinct())
            {
                if (await _store.Tasks.DeleteAsync(id, cancellationToken).ConfigureAwait(false))
                {
                    deleted.Add(id);
                }
            }
        }
        finally
        {
            _writeLock.Release();

            // Also after a storage failure: the tasks deleted before it are gone and the lists must follow.
            foreach (Guid id in deleted)
            {
                _notifier.Notify(DataEntityKind.Task, DataChangeKind.Deleted, id);
            }
        }

        return deleted.Count;
    }

    public async Task<IReadOnlyList<TagUsage>> GetTagsAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<TaskItem> tasks = await _store.Tasks.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return
        [
            .. tasks
                .SelectMany(t => t.Tags.Distinct(StringComparer.Ordinal))
                .GroupBy(tag => tag, StringComparer.Ordinal)
                .Select(group => new TagUsage(group.Key, group.Count()))
                .OrderByDescending(usage => usage.Count)
                .ThenBy(usage => usage.Tag, StringComparer.Ordinal),
        ];
    }

    private static bool Matches(TaskItem task, string search)
        => task.Title.Contains(search, StringComparison.CurrentCultureIgnoreCase)
            || (task.Description?.Contains(search, StringComparison.CurrentCultureIgnoreCase) ?? false)
            || (task.Requester?.Contains(search, StringComparison.CurrentCultureIgnoreCase) ?? false)
            || task.Tags.Any(tag => tag.Contains(search, StringComparison.CurrentCultureIgnoreCase));

    private static DateTimeOffset? NextCompletedAt(TaskItem existing, TaskItemStatus status, DateTimeOffset now)
    {
        if (status != TaskItemStatus.Done)
        {
            return null;
        }

        return existing.Status == TaskItemStatus.Done ? existing.CompletedAt ?? now : now;
    }

    private static KeyNotFoundException UnknownTask(Guid id) => new($"No task has the id {id:D}.");

    private async Task<TaskItem> GetExistingAsync(Guid id, CancellationToken cancellationToken)
        => await _store.Tasks.GetAsync(id, cancellationToken).ConfigureAwait(false) ?? throw UnknownTask(id);

    private async Task SaveAsync(TaskItem task, CancellationToken cancellationToken)
    {
        if (!await _store.Tasks.UpdateAsync(task, cancellationToken).ConfigureAwait(false))
        {
            throw UnknownTask(task.Id);
        }
    }

    private async Task<TaskDraft> ValidateAsync(TaskDraft draft, CancellationToken cancellationToken)
    {
        List<string> errors = [];
        TaskDraft clean = draft with
        {
            Title = draft.Title?.Trim() ?? string.Empty,
            Description = DomainRules.BlankToNull(draft.Description),
            Requester = DomainRules.TrimToNull(draft.Requester),
            Tags = DomainRules.NormalizeTags(draft.Tags, errors),
        };

        DomainRules.RequireLength(errors, "The title", clean.Title, DomainLimits.TitleMaxLength, required: true);
        DomainRules.RequireLength(errors, "The description", clean.Description, DomainLimits.DescriptionMaxLength, required: false);
        DomainRules.RequireLength(errors, "The requester", clean.Requester, DomainLimits.RequesterMaxLength, required: false);
        if (!Enum.IsDefined(clean.Status))
        {
            errors.Add("The status is not valid.");
        }

        if (!Enum.IsDefined(clean.Priority))
        {
            errors.Add("The priority is not valid.");
        }

        if (!Enum.IsDefined(clean.Kind))
        {
            errors.Add("The kind is not valid.");
        }

        if (await _store.Topics.GetAsync(clean.TopicId, cancellationToken).ConfigureAwait(false) is null)
        {
            errors.Add("The topic does not exist.");
        }

        return errors.Count > 0 ? throw new DomainValidationException(errors) : clean;
    }
}
