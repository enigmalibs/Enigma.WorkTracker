using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;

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

        // Parents first: projects, topics, then the items of each topic.
        await target.Projects.InsertManyAsync(await source.Projects.GetAllAsync(cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);
        await target.Topics.InsertManyAsync(await source.Topics.GetAllAsync(cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);
        await target.Tasks.InsertManyAsync(await source.Tasks.GetAllAsync(cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);
        await target.FollowUps.InsertManyAsync(await source.FollowUps.GetAllAsync(cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);
    }
}
