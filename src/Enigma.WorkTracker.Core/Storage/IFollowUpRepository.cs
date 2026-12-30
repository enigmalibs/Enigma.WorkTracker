using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.Storage;

/// <summary>Storage of <see cref="FollowUp"/>s.</summary>
public interface IFollowUpRepository : IRepository<FollowUp>
{
    /// <summary>The follow-ups of <paramref name="topicId"/>, in creation order.</summary>
    Task<IReadOnlyList<FollowUp>> GetByTopicAsync(Guid topicId, CancellationToken cancellationToken = default);

    /// <summary>The number of follow-ups per topic; a topic without any is left out.</summary>
    Task<IReadOnlyDictionary<Guid, int>> CountByTopicAsync(CancellationToken cancellationToken = default);

    /// <summary>Removes every follow-up of <paramref name="topicId"/>; returns how many were removed.</summary>
    Task<int> DeleteByTopicAsync(Guid topicId, CancellationToken cancellationToken = default);
}
