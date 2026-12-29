using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Exchange;
using Enigma.WorkTracker.Core.Reminders;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Services;

/// <summary>What the pages ask for most reads only what it shows, never every task or follow-up.</summary>
public sealed class ScopedReadTests : IAsyncLifetime
{
    private readonly CountingStore _store = new(new InMemoryWorkTrackerStore());
    private readonly RecordingNotifier _notifier = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 12, 14, 9, 0, 0, TimeSpan.Zero));
    private readonly DataWriteLock _writeLock = new();
    private readonly Project _project = Entities.Project("ERP");
    private readonly Topic _topic;

    public ScopedReadTests()
    {
        _topic = Entities.Topic(_project.Id, "Migration");
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        Topic other = Entities.Topic(_project.Id, "Other", sortOrder: 1);
        await _store.InsertAllAsync(
            new WorkspaceData(
                [_project],
                [_topic, other],
                [Entities.Task(_topic.Id, "mine"), Entities.Task(other.Id, "not mine")],
                [Entities.FollowUp(_topic.Id, "mine"), Entities.FollowUp(other.Id, "not mine")]),
            Ct);
    }

    public ValueTask DisposeAsync()
    {
        _writeLock.Dispose();
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task OpeningATopic_ReadsNoWholeCollection()
    {
        TopicInProject? found = await new WorkspaceService(_store).FindTopicAsync(_topic.Id, Ct);
        TaskItem task = Assert.Single(await new TaskService(_store, _notifier, _time, _writeLock).GetAllAsync(new TaskQuery { TopicId = _topic.Id, IncludeClosed = true }, Ct));
        FollowUp followUp = Assert.Single(await new FollowUpService(_store, _notifier, _time, _writeLock).GetAllAsync(new FollowUpQuery { TopicId = _topic.Id }, Ct));

        Assert.Equal(new TopicInProject(_project, new TopicOverview(_topic, 1, 0, 1)), found);
        Assert.Equal(("mine", "mine"), (task.Title, followUp.Title));
        Assert.Equal([0, 0, 0, 0], _store.FullReads);
    }

    [Fact]
    public async Task TheOverview_TheReminders_AndTheTags_ReadNoWholeTaskOrFollowUp()
    {
        await new WorkspaceService(_store).GetOverviewAsync(cancellationToken: Ct);
        await new ReminderService(_store, new FakeAppSettingsStore(), _time).GetRemindersAsync(cancellationToken: Ct);
        await new TaskService(_store, _notifier, _time, _writeLock).GetTagsAsync(Ct);

        Assert.Equal([2, 2, 0, 0], _store.FullReads);
    }

    [Fact]
    public async Task ChangingATopic_ReadsOnlyThoseOfItsProject()
    {
        TopicService topics = new(_store, _notifier, _time, _writeLock);

        Topic created = await topics.CreateAsync(new TopicDraft { ProjectId = _project.Id, Name = "New" }, Ct);
        await topics.UpdateAsync(created.Id, new TopicDraft { ProjectId = _project.Id, Name = "Renamed" }, Ct);
        await topics.MoveAsync(created.Id, -1, Ct);
        await new ProjectService(_store, _notifier, _time, _writeLock).DeleteAsync(_project.Id, Ct);

        Assert.Equal([0, 0, 0, 0], _store.FullReads);
    }

    [Fact]
    public async Task FindTopic_WithoutTheTopic_OrItsProject_FindsNothing()
    {
        Topic orphan = Entities.Topic(Guid.NewGuid(), "Orphan");
        await _store.Topics.InsertAsync(orphan, Ct);
        WorkspaceService workspace = new(_store);

        Assert.Null(await workspace.FindTopicAsync(Guid.NewGuid(), Ct));
        Assert.Null(await workspace.FindTopicAsync(orphan.Id, Ct));
    }
}
