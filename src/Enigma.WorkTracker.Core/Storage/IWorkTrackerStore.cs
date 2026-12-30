using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Exchange;

namespace Enigma.WorkTracker.Core.Storage;

/// <summary>One storage back-end: the four repositories over the same data.</summary>
public interface IWorkTrackerStore : IAsyncDisposable
{
    IProjectRepository Projects { get; }

    ITopicRepository Topics { get; }

    ITaskRepository Tasks { get; }

    IFollowUpRepository FollowUps { get; }

    /// <summary>Prepares the storage (creates files or schema). Idempotent.</summary>
    Task InitializeAsync(CancellationToken cancellationToken = default);

    /// <summary>Adds every item of <paramref name="data"/>, or none when it fails or is cancelled.</summary>
    Task InsertAllAsync(WorkspaceData data, CancellationToken cancellationToken = default);
}
