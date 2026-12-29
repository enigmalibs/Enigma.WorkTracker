using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Services;

namespace Enigma.WorkTracker.Desktop.UnitTests.Fakes;

/// <summary>An <see cref="IWorkspaceService"/> that cannot be read.</summary>
public sealed class FailingWorkspace(Exception failure) : IWorkspaceService
{
    public Task<WorkspaceOverview> GetOverviewAsync(bool includeArchived = false, CancellationToken cancellationToken = default)
        => Task.FromException<WorkspaceOverview>(failure);

    public Task<TopicInProject?> FindTopicAsync(Guid topicId, CancellationToken cancellationToken = default)
        => Task.FromException<TopicInProject?>(failure);
}
