using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.Storage;

/// <summary>Storage of <see cref="Project"/>s.</summary>
public interface IProjectRepository : IRepository<Project>;

/// <summary>Storage of <see cref="Topic"/>s.</summary>
public interface ITopicRepository : IRepository<Topic>
{
    /// <summary>The topics of <paramref name="projectId"/>, in creation order.</summary>
    Task<IReadOnlyList<Topic>> GetByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>Removes every topic of <paramref name="projectId"/>; returns how many were removed.</summary>
    Task<int> DeleteByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);
}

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

/// <summary>Storage of <see cref="FollowUp"/>s.</summary>
public interface IFollowUpRepository : IRepository<FollowUp>
{
    /// <summary>The follow-ups of <paramref name="topicId"/>, in creation order.</summary>
    Task<IReadOnlyList<FollowUp>> GetByTopicAsync(Guid topicId, CancellationToken cancellationToken = default);

    /// <summary>The number of follow-ups per topic; a topic without any is left out.</summary>
    Task<IReadOnlyDictionary<Guid, int>> CountByTopicAsync(CancellationToken cancellationToken = default);

    /// <summary>Removes every follow-up of <paramref name="topicId"/>; returns how many were removed.</summary>
    Task<int> DeleteByTopicAsync(Guid topicId, CancellationToken cancellationToken = default);
}
