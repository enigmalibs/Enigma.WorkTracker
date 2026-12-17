using System;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.WorkTracker.Core.Services;

/// <summary>
/// The one write lock every service shares, so writes that check other entities (a parent exists, a
/// cascade) cannot interleave: "create a task in a topic" and "delete that topic" run one after the other.
/// </summary>
public sealed class DataWriteLock : IDisposable
{
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    public Task WaitAsync(CancellationToken cancellationToken = default) => _semaphore.WaitAsync(cancellationToken);

    public void Release() => _semaphore.Release();

    public void Dispose() => _semaphore.Dispose();
}
