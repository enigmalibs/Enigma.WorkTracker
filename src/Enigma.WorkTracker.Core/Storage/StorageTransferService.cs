using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Exchange;

namespace Enigma.WorkTracker.Core.Storage;

/// <summary>Copies every item from one store to an empty one, ids and timestamps unchanged.</summary>
public sealed class StorageTransferService
{
    public async Task CopyAllAsync(IWorkTrackerStore source, IWorkTrackerStore target, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);

        if ((await target.Projects.GetAllAsync(cancellationToken).ConfigureAwait(false)).Count > 0
            || (await target.Topics.GetAllAsync(cancellationToken).ConfigureAwait(false)).Count > 0
            || (await target.Tasks.GetAllAsync(cancellationToken).ConfigureAwait(false)).Count > 0
            || (await target.FollowUps.GetAllAsync(cancellationToken).ConfigureAwait(false)).Count > 0)
        {
            throw new StorageException("The new storage already holds data. Choose an empty location, or do not copy the current data.");
        }

        // All or nothing: a copy that stopped half-way would make the next attempt find a target that holds data.
        WorkspaceData data = new(
            await source.Projects.GetAllAsync(cancellationToken).ConfigureAwait(false),
            await source.Topics.GetAllAsync(cancellationToken).ConfigureAwait(false),
            await source.Tasks.GetAllAsync(cancellationToken).ConfigureAwait(false),
            await source.FollowUps.GetAllAsync(cancellationToken).ConfigureAwait(false));
        await target.InsertAllAsync(data, cancellationToken).ConfigureAwait(false);
    }
}
