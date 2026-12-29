using System;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.UnitTests.Fakes;

namespace Enigma.WorkTracker.Desktop.UnitTests.Fakes;

/// <summary>The real Core services over an in-memory store.</summary>
public sealed class TestWorkspace : IDisposable
{
    public TestWorkspace()
    {
        Workspace = new WorkspaceService(Store);
        Projects = new ProjectService(Store, Notifier, Time, WriteLock);
        Topics = new TopicService(Store, Notifier, Time, WriteLock);
        Tasks = new TaskService(Store, Notifier, Time, WriteLock);
        FollowUps = new FollowUpService(Store, Notifier, Time, WriteLock);
    }

    public InMemoryWorkTrackerStore Store { get; } = new();

    public DataChangeNotifier Notifier { get; } = new();

    public FixedTimeProvider Time { get; } = new(new DateTimeOffset(2026, 12, 29, 9, 30, 45, TimeSpan.Zero));

    public DataWriteLock WriteLock { get; } = new();

    public WorkspaceService Workspace { get; }

    public ProjectService Projects { get; }

    public TopicService Topics { get; }

    public TaskService Tasks { get; }

    public FollowUpService FollowUps { get; }

    public void Dispose() => WriteLock.Dispose();
}
