using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Exchange;
using Enigma.WorkTracker.Core.Storage;

namespace Enigma.WorkTracker.Core.UnitTests.Fakes;

/// <summary>
/// Counts what is asked of each collection of a store: the writes, each of them a file write or a transaction, and
/// the reads of everything.
/// </summary>
public sealed class CountingStore : IWorkTrackerStore
{
    private readonly IWorkTrackerStore _inner;

    public CountingStore(IWorkTrackerStore inner)
    {
        _inner = inner;
        Projects = CallCounter.Over(inner.Projects);
        Topics = CallCounter.Over(inner.Topics);
        Tasks = CallCounter.Over(inner.Tasks);
        FollowUps = CallCounter.Over(inner.FollowUps);
    }

    public IProjectRepository Projects { get; }

    public ITopicRepository Topics { get; }

    public ITaskRepository Tasks { get; }

    public IFollowUpRepository FollowUps { get; }

    /// <summary>The writes so far: projects, topics, tasks, follow-ups.</summary>
    public int[] Writes => [.. Counters.Select(counter => counter.Writes)];

    /// <summary>How many times everything was read, in the same order.</summary>
    public int[] FullReads => [.. Counters.Select(counter => counter.FullReads)];

    /// <summary>All calls so far, reads and writes: 0 as long as no data was touched.</summary>
    public int Calls => InsertedTogether + Counters.Sum(counter => counter.Calls);

    private CallCounter[] Counters => [CallCounter.Of(Projects), CallCounter.Of(Topics), CallCounter.Of(Tasks), CallCounter.Of(FollowUps)];

    public Task InitializeAsync(CancellationToken cancellationToken = default) => _inner.InitializeAsync(cancellationToken);

    /// <summary>How many times <see cref="InsertAllAsync"/> was called.</summary>
    public int InsertedTogether { get; private set; }

    public Task InsertAllAsync(WorkspaceData data, CancellationToken cancellationToken = default)
    {
        InsertedTogether++;
        return _inner.InsertAllAsync(data, cancellationToken);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

/// <summary>Stands before a repository and counts the calls: any member that does not start with "Get" or "Count" writes.</summary>
public class CallCounter : DispatchProxy
{
    private object? _repository;

    public int Calls { get; private set; }

    public int Writes { get; private set; }

    public int FullReads { get; private set; }

    public static T Over<T>(T repository)
        where T : class
    {
        T proxy = Create<T, CallCounter>();
        ((CallCounter)(object)proxy)._repository = repository;
        return proxy;
    }

    public static CallCounter Of(object proxy) => (CallCounter)proxy;

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        ArgumentNullException.ThrowIfNull(targetMethod);
        Calls++;
        if (targetMethod.Name == nameof(IRepository<>.GetAllAsync))
        {
            FullReads++;
        }
        else if (!targetMethod.Name.StartsWith("Get", StringComparison.Ordinal) && !targetMethod.Name.StartsWith("Count", StringComparison.Ordinal))
        {
            Writes++;
        }

        return targetMethod.Invoke(_repository, args);
    }
}
