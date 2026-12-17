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
}
