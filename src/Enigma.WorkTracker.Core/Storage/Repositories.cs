using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.Storage;

/// <summary>Storage of <see cref="Project"/>s.</summary>
public interface IProjectRepository : IRepository<Project>;

/// <summary>Storage of <see cref="Topic"/>s.</summary>
public interface ITopicRepository : IRepository<Topic>
{
    /// <summary>Removes every topic of <paramref name="projectId"/>; returns how many were removed.</summary>
    Task<int> DeleteByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);
}

/// <summary>Storage of <see cref="TaskItem"/>s.</summary>
public interface ITaskRepository : IRepository<TaskItem>
{
    /// <summary>Removes every task of <paramref name="topicId"/>; returns how many were removed.</summary>
    Task<int> DeleteByTopicAsync(Guid topicId, CancellationToken cancellationToken = default);
}

/// <summary>Storage of <see cref="FollowUp"/>s.</summary>
public interface IFollowUpRepository : IRepository<FollowUp>
{
    /// <summary>Removes every follow-up of <paramref name="topicId"/>; returns how many were removed.</summary>
    Task<int> DeleteByTopicAsync(Guid topicId, CancellationToken cancellationToken = default);
}
