using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Reminders;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Reminders;

public sealed class ReminderCalculatorTests
{
    private static readonly DateOnly Today = new(2026, 12, 13);
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);
    private static readonly ReminderSettings Defaults = new();

    private static readonly Project DefaultProject = Entities.Project("ERP");
    private static readonly Topic DefaultTopic = Entities.Topic(DefaultProject.Id, "Migration");

    private static TaskItem NewTask(
        string title = "Task",
        TaskItemStatus status = TaskItemStatus.Todo,
        TaskPriority priority = TaskPriority.Normal,
        int? dueInDays = null,
        DateTimeOffset? updatedAt = null,
        Guid? topicId = null,
        IReadOnlyList<string>? tags = null,
        ActivityKind kind = ActivityKind.General) => new()
        {
            Id = Guid.NewGuid(),
            TopicId = topicId ?? DefaultTopic.Id,
            Title = title,
            Kind = kind,
            Status = status,
            Priority = priority,
            DueDate = dueInDays is { } days ? Today.AddDays(days) : null,
            Tags = tags ?? [],
            CreatedAt = Now,
            UpdatedAt = updatedAt ?? Now,
        };

    private static IReadOnlyList<Reminder> Calculate(
        IReadOnlyList<TaskItem>? tasks = null,
        ReminderSettings? settings = null,
        TimeZoneInfo? zone = null,
        IReadOnlyList<Topic>? topics = null,
        IReadOnlyList<Project>? projects = null)
        => ReminderCalculator.Calculate(
            tasks ?? [],
            topics ?? [DefaultTopic],
            projects ?? [DefaultProject],
            Today,
            settings ?? Defaults,
            zone ?? TimeZoneInfo.Utc);

    public static TheoryData<TaskItemStatus, TaskPriority, int?, ReminderKind, ReminderSeverity, string, int?> TaskRuleRows => new()
    {
        // Rule 1 — overdue
        { TaskItemStatus.Todo, TaskPriority.Normal, -1, ReminderKind.TaskOverdue, ReminderSeverity.Critical, "Overdue by 1 day", -1 },
        { TaskItemStatus.InProgress, TaskPriority.Normal, -3, ReminderKind.TaskOverdue, ReminderSeverity.Critical, "Overdue by 3 days", -3 },
        // Rule 2 — due today
        { TaskItemStatus.Todo, TaskPriority.Normal, 0, ReminderKind.TaskDueToday, ReminderSeverity.High, "Due today", 0 },
        // Rule 3 — blocked, with or without a due date
        { TaskItemStatus.Blocked, TaskPriority.Normal, null, ReminderKind.TaskBlocked, ReminderSeverity.High, "Blocked", null },
        { TaskItemStatus.Blocked, TaskPriority.Low, 10, ReminderKind.TaskBlocked, ReminderSeverity.High, "Blocked", 10 },
        // Rule 4 — due soon: tomorrow and the DueSoonDays boundary
        { TaskItemStatus.Todo, TaskPriority.Normal, 1, ReminderKind.TaskDueSoon, ReminderSeverity.Medium, "Due tomorrow", 1 },
        { TaskItemStatus.Waiting, TaskPriority.Normal, 2, ReminderKind.TaskDueSoon, ReminderSeverity.Medium, "Due in 2 days", 2 },
        { TaskItemStatus.Todo, TaskPriority.Normal, 3, ReminderKind.TaskDueSoon, ReminderSeverity.Medium, "Due in 3 days", 3 },
        // Rule 5 — high priority
        { TaskItemStatus.Todo, TaskPriority.Urgent, null, ReminderKind.TaskHighPriority, ReminderSeverity.High, "Urgent", null },
        { TaskItemStatus.InProgress, TaskPriority.High, 10, ReminderKind.TaskHighPriority, ReminderSeverity.Medium, "High priority", 10 },
        // Rule 6 — to test
        { TaskItemStatus.ToTest, TaskPriority.Normal, null, ReminderKind.TaskToTest, ReminderSeverity.Medium, "Ready to test", null },
        { TaskItemStatus.ToTest, TaskPriority.Low, 20, ReminderKind.TaskToTest, ReminderSeverity.Medium, "Ready to test", 20 },
        // An idea is reminded for its due date only (rules 1, 2 and 4)
        { TaskItemStatus.Idea, TaskPriority.Urgent, -2, ReminderKind.TaskOverdue, ReminderSeverity.Critical, "Overdue by 2 days", -2 },
        { TaskItemStatus.Idea, TaskPriority.Normal, 0, ReminderKind.TaskDueToday, ReminderSeverity.High, "Due today", 0 },
        { TaskItemStatus.Idea, TaskPriority.Normal, 1, ReminderKind.TaskDueSoon, ReminderSeverity.Medium, "Due tomorrow", 1 },
    };

    [Theory]
    [MemberData(nameof(TaskRuleRows))]
    public void TaskRule_ProducesTheExpectedReminder(
        TaskItemStatus status, TaskPriority priority, int? dueInDays, ReminderKind kind, ReminderSeverity severity, string detail, int? dateInDays)
    {
        TaskItem task = NewTask("Report", status, priority, dueInDays);

        Reminder reminder = Assert.Single(Calculate([task]));

        Assert.Equal(kind, reminder.Kind);
        Assert.Equal(severity, reminder.Severity);
        Assert.Equal(detail, reminder.Detail);
        Assert.Equal(dateInDays is { } days ? Today.AddDays(days) : null, reminder.Date);
        Assert.Equal("Report", reminder.Title);
        Assert.Equal(task.Id, reminder.TaskId);
    }

    [Theory]
    [InlineData(TaskItemStatus.Todo, TaskPriority.Normal, 4)]           // DueSoonDays + 1
    [InlineData(TaskItemStatus.Todo, TaskPriority.Normal, null)]        // nothing to say
    [InlineData(TaskItemStatus.Idea, TaskPriority.Urgent, null)]        // an idea is not reminded for its priority
    [InlineData(TaskItemStatus.Idea, TaskPriority.High, 10)]
    [InlineData(TaskItemStatus.Done, TaskPriority.Urgent, -5)]          // closed tasks are ignored
    [InlineData(TaskItemStatus.Cancelled, TaskPriority.Urgent, -5)]
    public void Task_WithoutAMatchingRule_ProducesNoReminder(TaskItemStatus status, TaskPriority priority, int? dueInDays)
    {
        Assert.Empty(Calculate([NewTask(status: status, priority: priority, dueInDays: dueInDays)]));
    }

    [Fact]
    public void Task_OverdueBlockedAndUrgent_YieldsOnlyTheOverdueReminder()
    {
        Reminder reminder = Assert.Single(Calculate([NewTask(status: TaskItemStatus.Blocked, priority: TaskPriority.Urgent, dueInDays: -1)]));

        Assert.Equal(ReminderKind.TaskOverdue, reminder.Kind);
    }

    [Fact]
    public void Task_BlockedAndDueSoon_IsRemindedAsBlocked()
    {
        Assert.Equal(ReminderKind.TaskBlocked, Assert.Single(Calculate([NewTask(status: TaskItemStatus.Blocked, dueInDays: 2)])).Kind);
    }

    [Fact]
    public void Task_UrgentAndToTest_IsRemindedForItsPriority()
    {
        Assert.Equal(ReminderKind.TaskHighPriority, Assert.Single(Calculate([NewTask(status: TaskItemStatus.ToTest, priority: TaskPriority.Urgent)])).Kind);
    }

    [Theory]
    [InlineData(6, false, null)]
    [InlineData(7, true, "Waiting for 7 days")]
    [InlineData(9, true, "Waiting for 9 days")]
    public void WaitingTask_IsStaleFromWaitingStaleDays(int daysSinceUpdate, bool reminded, string? detail)
    {
        TaskItem task = NewTask(status: TaskItemStatus.Waiting, updatedAt: Now.AddDays(-daysSinceUpdate));

        IReadOnlyList<Reminder> reminders = Calculate([task]);

        if (!reminded)
        {
            Assert.Empty(reminders);
            return;
        }

        Reminder reminder = Assert.Single(reminders);
        Assert.Equal(ReminderKind.TaskWaitingStale, reminder.Kind);
        Assert.Equal(ReminderSeverity.Low, reminder.Severity);
        Assert.Equal(detail, reminder.Detail);
        Assert.Null(reminder.Date);
    }

    [Fact]
    public void WaitingTask_ComparesLocalDates()
    {
        // 23:00 UTC on Dec 5 is already Dec 6 at UTC+2: 7 local days before Dec 13, though 8 in UTC.
        TimeZoneInfo plusTwo = TimeZoneInfo.CreateCustomTimeZone("Test+2", TimeSpan.FromHours(2), "Test+2", "Test+2");
        TaskItem task = NewTask(status: TaskItemStatus.Waiting, updatedAt: new DateTimeOffset(2026, 12, 5, 23, 0, 0, TimeSpan.Zero));

        Assert.Equal("Waiting for 7 days", Assert.Single(Calculate([task], zone: plusTwo)).Detail);
        Assert.Equal("Waiting for 8 days", Assert.Single(Calculate([task], zone: TimeZoneInfo.Utc)).Detail);
    }

    [Fact]
    public void Thresholds_ComeFromTheSettings()
    {
        ReminderSettings settings = new() { DueSoonDays = 5, WaitingStaleDays = 2 };
        TaskItem dueIn5 = NewTask("Due in five", dueInDays: 5);
        TaskItem waiting = NewTask("Waiting", status: TaskItemStatus.Waiting, updatedAt: Now.AddDays(-2));

        IReadOnlyList<Reminder> reminders = Calculate([dueIn5, waiting], settings);

        Assert.Contains(reminders, reminder => reminder.Kind == ReminderKind.TaskDueSoon && reminder.Detail == "Due in 5 days");
        Assert.Contains(reminders, reminder => reminder.Kind == ReminderKind.TaskWaitingStale && reminder.Detail == "Waiting for 2 days");
    }

    [Fact]
    public void Reminders_AreOrderedBySeverity_ThenDate_NullsLast_ThenTitle()
    {
        IReadOnlyList<Reminder> reminders = Calculate(
        [
            NewTask("low", status: TaskItemStatus.Waiting, updatedAt: Now.AddDays(-10)),
            NewTask("b-blocked", status: TaskItemStatus.Blocked),
            NewTask("a-blocked", status: TaskItemStatus.Blocked),
            NewTask("today", dueInDays: 0),
            NewTask("overdue-2", dueInDays: -2),
            NewTask("Overdue-1", dueInDays: -1),
            NewTask("soon", dueInDays: 2),
        ]);

        Assert.Equal(
            ["overdue-2", "Overdue-1", "today", "a-blocked", "b-blocked", "soon", "low"],
            reminders.Select(reminder => reminder.Title));
    }

    [Fact]
    public void NegativeThresholds_AreTreatedAsZero()
    {
        ReminderSettings settings = new() { DueSoonDays = -3, WaitingStaleDays = -1 };

        Assert.Empty(Calculate([NewTask(dueInDays: 1)], settings: settings));
    }

    [Fact]
    public void Reminder_CarriesTheProjectTheTopicAndTheTags()
    {
        TaskItem task = NewTask("Report", dueInDays: -1, tags: ["erp", "client"]);

        Reminder reminder = Assert.Single(Calculate([task]));

        Assert.Equal(DefaultTopic.Id, reminder.TopicId);
        Assert.Equal(DefaultProject.Id, reminder.ProjectId);
        Assert.Equal("ERP", reminder.ProjectName);
        Assert.Equal("Migration", reminder.TopicName);
        Assert.Equal(["erp", "client"], reminder.Tags);
    }

    [Theory]
    [InlineData(ActivityKind.Meeting, -1)]           // overdue
    [InlineData(ActivityKind.PhoneCall, 0)]          // due today
    [InlineData(ActivityKind.Bug, 2)]                // due soon
    [InlineData(ActivityKind.General, -3)]
    public void Reminder_CarriesTheKindOfTheTask(ActivityKind kind, int dueInDays)
    {
        Reminder reminder = Assert.Single(Calculate([NewTask(dueInDays: dueInDays, kind: kind)]));

        Assert.Equal(kind, reminder.TaskKind);
    }

    [Fact]
    public void TaskUnderAnArchivedTopic_ProducesNoReminder()
    {
        Topic archived = Entities.Topic(DefaultProject.Id, "Old", isArchived: true);

        Assert.Empty(Calculate([NewTask(dueInDays: -1, topicId: archived.Id)], topics: [DefaultTopic, archived]));
    }

    [Fact]
    public void TaskUnderAnArchivedProject_ProducesNoReminder()
    {
        Project archived = Entities.Project("Old", isArchived: true);
        Topic topic = Entities.Topic(archived.Id, "Inside");

        Assert.Empty(Calculate([NewTask(dueInDays: -1, topicId: topic.Id)], topics: [topic], projects: [archived]));
    }

    [Fact]
    public void TaskWithAMissingTopicOrProject_ProducesNoReminder()
    {
        Topic orphanTopic = Entities.Topic(Guid.NewGuid(), "No project");

        Assert.Empty(Calculate([NewTask(dueInDays: -1, topicId: Guid.NewGuid())]));
        Assert.Empty(Calculate([NewTask(dueInDays: -1, topicId: orphanTopic.Id)], topics: [orphanTopic]));
    }
}
