using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Exchange;
using Enigma.WorkTracker.Core.Storage;

namespace Enigma.WorkTracker.Core.UnitTests.Fakes;

/// <summary>Counts the writes made to each collection of a store: a call costs one file write, or one transaction.</summary>
public sealed class CountingStore : IWorkTrackerStore
{
    private readonly IWorkTrackerStore _inner;

    public CountingStore(IWorkTrackerStore inner)
    {
        _inner = inner;
        Projects = WriteCounter.Over(inner.Projects);
        Topics = WriteCounter.Over(inner.Topics);
        Tasks = WriteCounter.Over(inner.Tasks);
        FollowUps = WriteCounter.Over(inner.FollowUps);
    }

    public IProjectRepository Projects { get; }

    public ITopicRepository Topics { get; }

    public ITaskRepository Tasks { get; }

    public IFollowUpRepository FollowUps { get; }

    /// <summary>The writes so far: projects, topics, tasks, follow-ups.</summary>
    public int[] Writes => [WriteCounter.Of(Projects), WriteCounter.Of(Topics), WriteCounter.Of(Tasks), WriteCounter.Of(FollowUps)];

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

/// <summary>Stands before a repository and counts the calls to any of its members that is not a read.</summary>
public class WriteCounter : DispatchProxy
{
    private object? _repository;
    private int _writes;

    public static T Over<T>(T repository)
        where T : class
    {
        T proxy = Create<T, WriteCounter>();
        ((WriteCounter)(object)proxy)._repository = repository;
        return proxy;
    }

    public static int Of(object proxy) => ((WriteCounter)proxy)._writes;

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        ArgumentNullException.ThrowIfNull(targetMethod);
        if (!targetMethod.Name.StartsWith("Get", StringComparison.Ordinal))
        {
            _writes++;
        }

        return targetMethod.Invoke(_repository, args);
    }
}
