using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;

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
    /// Returns how many tasks were deleted; a failure deletes none.
    /// </summary>
    Task<int> DeleteManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

    /// <summary>Every tag in use, with the number of tasks carrying it, most used first, then by tag.</summary>
    Task<IReadOnlyList<TagUsage>> GetTagsAsync(CancellationToken cancellationToken = default);
}
