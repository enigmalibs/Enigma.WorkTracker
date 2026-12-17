using System;
using System.Threading;
using System.Threading.Tasks;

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
}
