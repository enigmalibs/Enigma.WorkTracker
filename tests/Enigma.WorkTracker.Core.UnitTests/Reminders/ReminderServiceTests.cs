using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Reminders;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Reminders;

public sealed class ReminderServiceTests : IAsyncLifetime
{
    // 23:30 UTC on Dec 13 is Dec 14 at UTC+2: the service's "today" is the local date.
    private static readonly DateTimeOffset Start = new(2026, 12, 13, 23, 30, 0, TimeSpan.Zero);
    private static readonly DateOnly LocalToday = new(2026, 12, 14);
    private static readonly TimeZoneInfo PlusTwo = TimeZoneInfo.CreateCustomTimeZone("Test+2", TimeSpan.FromHours(2), "Test+2", "Test+2");

    private readonly InMemoryWorkTrackerStore _store = new();
    private readonly RecordingNotifier _notifier = new();
    private readonly FixedTimeProvider _time = new(Start, PlusTwo);
    private readonly DataWriteLock _writeLock = new();
    private readonly TaskService _tasks;
    private readonly FakeAppSettingsStore _settings = new(new AppSettings
    {
        Reminders = new ReminderSettings { DueSoonDays = 5, WaitingStaleDays = 2 },
    });

    private readonly ReminderService _service;
    private readonly Project _project = Entities.Project("ERP");
    private readonly Topic _topic;

    public ReminderServiceTests()
    {
        _tasks = new TaskService(_store, _notifier, _time, _writeLock);
        _service = new ReminderService(_store, _settings, _time);
        _topic = Entities.Topic(_project.Id, "Migration");
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await _store.Projects.InsertAsync(_project, Ct);
        await _store.Topics.InsertAsync(_topic, Ct);
    }

    public ValueTask DisposeAsync()
    {
        _writeLock.Dispose();
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task GetReminders_UsesTheLocalDate_TheStoredData_AndTheConfiguredThresholds()
    {
        await _tasks.CreateAsync(Draft("Due locally today") with { DueDate = LocalToday }, Ct);
        await _tasks.CreateAsync(Draft("Due in five") with { DueDate = LocalToday.AddDays(5) }, Ct);
        await _tasks.CreateAsync(Draft("Waiting") with { Status = TaskItemStatus.Waiting }, Ct);
        TaskItem finished = await _tasks.CreateAsync(Draft("Finished") with { DueDate = LocalToday.AddDays(-3) }, Ct);
        await _tasks.SetStatusAsync(finished.Id, TaskItemStatus.Done, Ct);

        _time.Advance(TimeSpan.FromDays(2));   // the waiting task becomes stale (2 days); "today" moves to Dec 16
        DateOnly today = LocalToday.AddDays(2);

        IReadOnlyList<Reminder> reminders = await _service.GetRemindersAsync(cancellationToken: Ct);

        Assert.Collection(
            reminders,
            reminder => Assert.Equal(("Due locally today", ReminderKind.TaskOverdue, "Overdue by 2 days"), (reminder.Title, reminder.Kind, reminder.Detail)),
            reminder => Assert.Equal(("Due in five", ReminderKind.TaskDueSoon, "Due in 3 days"), (reminder.Title, reminder.Kind, reminder.Detail)),
            reminder => Assert.Equal(("Waiting", ReminderKind.TaskWaitingStale, "Waiting for 2 days"), (reminder.Title, reminder.Kind, reminder.Detail)));
        Assert.Equal(today.AddDays(-2), reminders[0].Date);
    }

    [Fact]
    public async Task GetReminders_FollowsASettingsChange()
    {
        await _tasks.CreateAsync(Draft("In four days") with { DueDate = LocalToday.AddDays(4) }, Ct);
        Assert.Single(await _service.GetRemindersAsync(cancellationToken: Ct));

        await _settings.SaveAsync(_settings.Current with { Reminders = new ReminderSettings { DueSoonDays = 3 } }, Ct);

        Assert.Empty(await _service.GetRemindersAsync(cancellationToken: Ct));
    }

    [Fact]
    public async Task GetReminders_WithNoData_IsEmpty()
    {
        Assert.Empty(await _service.GetRemindersAsync(cancellationToken: Ct));
    }

    [Fact]
    public async Task GetReminders_AppliesTheFilter()
    {
        Topic other = Entities.Topic(_project.Id, "Training", sortOrder: 1);
        await _store.Topics.InsertAsync(other, Ct);
        await _tasks.CreateAsync(Draft("Here") with { DueDate = LocalToday }, Ct);
        await _tasks.CreateAsync(new TaskDraft { TopicId = other.Id, Title = "There", DueDate = LocalToday, Tags = ["client"] }, Ct);

        Assert.Equal(["Here", "There"], (await _service.GetRemindersAsync(cancellationToken: Ct)).Select(r => r.Title));
        Assert.Equal(["There"], (await _service.GetRemindersAsync(new ReminderFilter { TopicId = other.Id }, Ct)).Select(r => r.Title));
        Assert.Equal(["There"], (await _service.GetRemindersAsync(new ReminderFilter { Tag = "Client" }, Ct)).Select(r => r.Title));
    }

    [Fact]
    public async Task GetReminders_LeavesArchivedTopicsAndProjectsOut()
    {
        Topic archivedTopic = Entities.Topic(_project.Id, "Archived", sortOrder: 1, isArchived: true);
        Project archivedProject = Entities.Project("Old", sortOrder: 1, isArchived: true);
        Topic insideArchived = Entities.Topic(archivedProject.Id, "Inside");
        await _store.Topics.InsertAsync(archivedTopic, Ct);
        await _store.Projects.InsertAsync(archivedProject, Ct);
        await _store.Topics.InsertAsync(insideArchived, Ct);
        await _tasks.CreateAsync(new TaskDraft { TopicId = archivedTopic.Id, Title = "A", DueDate = LocalToday }, Ct);
        await _tasks.CreateAsync(new TaskDraft { TopicId = insideArchived.Id, Title = "B", DueDate = LocalToday }, Ct);

        Assert.Empty(await _service.GetRemindersAsync(cancellationToken: Ct));
    }

    private TaskDraft Draft(string title) => new() { TopicId = _topic.Id, Title = title };
}
