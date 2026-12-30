using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;

namespace Enigma.WorkTracker.Core.Storage;

/// <summary>Storage of <see cref="Topic"/>s.</summary>
public interface ITopicRepository : IRepository<Topic>
{
    /// <summary>The topics of <paramref name="projectId"/>, in creation order.</summary>
    Task<IReadOnlyList<Topic>> GetByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>Removes every topic of <paramref name="projectId"/>; returns how many were removed.</summary>
    Task<int> DeleteByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);
}
