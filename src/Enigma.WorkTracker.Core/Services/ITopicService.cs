using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.Services;

/// <summary>Reads, validates and changes topics.</summary>
public interface ITopicService
{
    /// <summary>
    /// Every topic, in the order of its project, then by <see cref="Topic.SortOrder"/> and name. Without
    /// <paramref name="includeArchived"/>, archived topics and the topics of archived projects are left out.
    /// </summary>
    Task<IReadOnlyList<Topic>> GetAllAsync(bool includeArchived = false, CancellationToken cancellationToken = default);

    /// <summary>The topics of one project, in order; archived ones only on request.</summary>
    Task<IReadOnlyList<Topic>> GetByProjectAsync(Guid projectId, bool includeArchived = false, CancellationToken cancellationToken = default);

    Task<Topic?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Creates a topic, placed last in its project.</summary>
    Task<Topic> CreateAsync(TopicDraft draft, CancellationToken cancellationToken = default);

    /// <summary>
    /// Renames, describes, archives or unarchives a topic. Another <see cref="TopicDraft.ProjectId"/> moves the
    /// topic to that project, placed last.
    /// </summary>
    Task<Topic> UpdateAsync(Guid id, TopicDraft draft, CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves the topic <paramref name="offset"/> places among the topics of its project (negative = up), clamped
    /// to the ends, then renumbers <see cref="Topic.SortOrder"/> from 0.
    /// </summary>
    Task<Topic> MoveAsync(Guid id, int offset, CancellationToken cancellationToken = default);

    /// <summary>Deletes the topic with its tasks and follow-ups, children first, and raises one notification.</summary>
    Task<DeletionSummary> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
