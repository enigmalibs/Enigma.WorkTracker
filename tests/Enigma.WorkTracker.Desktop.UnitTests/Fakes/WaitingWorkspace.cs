using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Services;

namespace Enigma.WorkTracker.Desktop.UnitTests.Fakes;

/// <summary>An <see cref="IWorkspaceService"/> that answers nothing until it is cancelled: a slow storage.</summary>
public sealed class WaitingWorkspace : IWorkspaceService
{
    public Task<WorkspaceOverview> GetOverviewAsync(bool includeArchived = false, CancellationToken cancellationToken = default)
        => WaitAsync<WorkspaceOverview>(cancellationToken);

    public Task<TopicInProject?> FindTopicAsync(Guid topicId, CancellationToken cancellationToken = default)
        => WaitAsync<TopicInProject?>(cancellationToken);

    private static async Task<T> WaitAsync<T>(CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        throw new InvalidOperationException("Not reached.");
    }
}
