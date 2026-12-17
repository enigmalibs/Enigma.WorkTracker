using System;
using System.IO;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant.Tools;
using Enigma.WorkTracker.Core;
using Enigma.WorkTracker.Core.Reminders;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.Storage.Json;
using Microsoft.Extensions.Logging.Abstractions;

namespace Enigma.WorkTracker.Assistant.UnitTests.Fakes;

/// <summary>The real Core services over a JSON store in a temporary home directory, deleted on dispose.</summary>
public sealed class WorkTrackerServices : IAsyncDisposable
{
    private WorkTrackerServices(string root, JsonWorkTrackerStore store, FixedTimeProvider time)
    {
        Paths = new AppPaths(root);
        Store = store;
        Time = time;
        Projects = new ProjectService(store, Notifier, time, WriteLock);
        Topics = new TopicService(store, Notifier, time, WriteLock);
        Workspace = new WorkspaceService(store);
        Tasks = new TaskService(store, Notifier, time, WriteLock);
        FollowUps = new FollowUpService(store, Notifier, time, WriteLock);
        Reminders = new ReminderService(store, Settings, time);
        WorkspaceTools = new AssistantWorkspaceToolService(Workspace, Projects, Topics);
        Tools = new AssistantToolService(Tasks, FollowUps, Reminders, Workspace);
        FileTools = new AssistantFileToolService(Settings, Paths, PdfConverter);
        Toolset = new AssistantToolset(WorkspaceTools, Tools, FileTools);
    }

    public AppPaths Paths { get; }

    public JsonWorkTrackerStore Store { get; }

    public FixedTimeProvider Time { get; }

    public DataChangeNotifier Notifier { get; } = new();

    public DataWriteLock WriteLock { get; } = new();

    /// <summary>The settings the services read: file access is off until a test turns it on.</summary>
    public FakeAppSettingsStore Settings { get; } = new();

    public ProjectService Projects { get; }

    public TopicService Topics { get; }

    public WorkspaceService Workspace { get; }

    public TaskService Tasks { get; }

    public FollowUpService FollowUps { get; }

    public ReminderService Reminders { get; }

    public AssistantWorkspaceToolService WorkspaceTools { get; }

    public AssistantToolService Tools { get; }

    public FakePdfConverter PdfConverter { get; } = new();

    public AssistantFileToolService FileTools { get; }

    public AssistantToolset Toolset { get; }

    public static async Task<WorkTrackerServices> CreateAsync()
    {
        string root = Path.Combine(Path.GetTempPath(), "worktracker-assistant-" + Guid.NewGuid().ToString("N"));
        JsonWorkTrackerStore store = new(Path.Combine(root, "data"), NullLogger<JsonWorkTrackerStore>.Instance);
        await store.InitializeAsync();
        return new WorkTrackerServices(root, store, new FixedTimeProvider(new DateTimeOffset(2026, 12, 13, 9, 0, 0, TimeSpan.Zero)));
    }

    public async ValueTask DisposeAsync()
    {
        await Store.DisposeAsync();
        WriteLock.Dispose();
        if (Directory.Exists(Paths.RootDirectory))
        {
            Directory.Delete(Paths.RootDirectory, recursive: true);
        }
    }
}
