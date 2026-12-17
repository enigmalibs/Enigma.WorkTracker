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
        IReadOnlyList<Project> projects = await source.Projects.GetAllAsync(cancellationToken).ConfigureAwait(false);
        foreach (Project project in projects)
        {
            await target.Projects.InsertAsync(project, cancellationToken).ConfigureAwait(false);
        }

        IReadOnlyList<Topic> topics = await source.Topics.GetAllAsync(cancellationToken).ConfigureAwait(false);
        foreach (Topic topic in topics)
        {
            await target.Topics.InsertAsync(topic, cancellationToken).ConfigureAwait(false);
        }

        IReadOnlyList<TaskItem> tasks = await source.Tasks.GetAllAsync(cancellationToken).ConfigureAwait(false);
        foreach (TaskItem task in tasks)
        {
            await target.Tasks.InsertAsync(task, cancellationToken).ConfigureAwait(false);
        }

        IReadOnlyList<FollowUp> followUps = await source.FollowUps.GetAllAsync(cancellationToken).ConfigureAwait(false);
        foreach (FollowUp followUp in followUps)
        {
            await target.FollowUps.InsertAsync(followUp, cancellationToken).ConfigureAwait(false);
        }
    }
}
