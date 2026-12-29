using System;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.WorkTracker.Core.Services;

/// <summary>The tree of projects and topics, with counts, read in one pass over the store.</summary>
public interface IWorkspaceService
{
    /// <summary>
    /// Projects in their order, each with its topics in their order. Without <paramref name="includeArchived"/>,
    /// archived projects and archived topics are left out.
    /// </summary>
    Task<WorkspaceOverview> GetOverviewAsync(bool includeArchived = false, CancellationToken cancellationToken = default);

    /// <summary>One topic, archived or not; <see langword="null"/> when it or its project does not exist.</summary>
    Task<TopicInProject?> FindTopicAsync(Guid topicId, CancellationToken cancellationToken = default);
}
