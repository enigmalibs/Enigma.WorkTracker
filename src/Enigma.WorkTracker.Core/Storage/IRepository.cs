using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.WorkTracker.Core.Storage;

/// <summary>
/// Minimal storage operations on one entity type. Filtering, sorting and integrity rules live in the
/// services, so every storage provider behaves the same.
/// </summary>
public interface IRepository<T>
    where T : class
{
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<T?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task InsertAsync(T item, CancellationToken cancellationToken = default);

    /// <summary>Replaces the stored item with the same id; <see langword="false"/> when the id is unknown.</summary>
    Task<bool> UpdateAsync(T item, CancellationToken cancellationToken = default);

    /// <summary><see langword="false"/> when the id is unknown.</summary>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    // The batches: one write each, whatever the number of items, and all or nothing when it fails or is cancelled.

    /// <summary>Adds every item, in order.</summary>
    Task InsertManyAsync(IReadOnlyCollection<T> items, CancellationToken cancellationToken = default);

    /// <summary>Replaces the items whose id is stored and adds the others, in order; returns the ids that were added.</summary>
    Task<IReadOnlySet<Guid>> SaveManyAsync(IReadOnlyCollection<T> items, CancellationToken cancellationToken = default);

    /// <summary>Removes the items with these ids; returns the ids that were known.</summary>
    Task<IReadOnlySet<Guid>> DeleteManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);
}
