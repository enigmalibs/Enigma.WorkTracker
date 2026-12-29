using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.Storage;

/// <summary>Storage of <see cref="TaskItem"/>s.</summary>
public interface ITaskRepository : IRepository<TaskItem>
{
    /// <summary>The tasks of <paramref name="topicId"/>, in creation order.</summary>
    Task<IReadOnlyList<TaskItem>> GetByTopicAsync(Guid topicId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The tasks, in creation order, for a use that shows no description: <see cref="TaskItem.Description"/> is
    /// always <see langword="null"/>, and never read. Do not save one of them.
    /// </summary>
    Task<IReadOnlyList<TaskItem>> GetWithoutDescriptionAsync(bool includeClosed, CancellationToken cancellationToken = default);

    /// <summary>The number of tasks per topic and status; what has no task is left out.</summary>
    Task<IReadOnlyList<TaskCount>> CountByTopicAsync(CancellationToken cancellationToken = default);

    /// <summary>Removes every task of <paramref name="topicId"/>; returns how many were removed.</summary>
    Task<int> DeleteByTopicAsync(Guid topicId, CancellationToken cancellationToken = default);
}
