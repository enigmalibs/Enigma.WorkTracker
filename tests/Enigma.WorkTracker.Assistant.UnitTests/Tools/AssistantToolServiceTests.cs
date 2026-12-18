using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant.Tools;
using Enigma.WorkTracker.Assistant.UnitTests.Fakes;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Xunit;

namespace Enigma.WorkTracker.Assistant.UnitTests.Tools;

public sealed class AssistantToolServiceTests : IAsyncLifetime
{
    private readonly List<DataChangedEventArgs> _changes = [];
    private WorkTrackerServices _services = null!;   // Set in InitializeAsync, before any test runs.
    private Project _erp = null!;
    private Topic _migration = null!;
    private Topic _training = null!;
    private Project _web = null!;
    private Topic _design = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AssistantToolService Tools => _services.Tools;

    public async ValueTask InitializeAsync()
    {
        _services = await WorkTrackerServices.CreateAsync();
        _erp = await _services.Projects.CreateAsync(new ProjectDraft { Name = "ERP" }, Ct);
        _web = await _services.Projects.CreateAsync(new ProjectDraft { Name = "Website" }, Ct);
        _migration = await _services.Topics.CreateAsync(new TopicDraft { ProjectId = _erp.Id, Name = "Migration" }, Ct);
        _training = await _services.Topics.CreateAsync(new TopicDraft { ProjectId = _erp.Id, Name = "Training" }, Ct);
        _design = await _services.Topics.CreateAsync(new TopicDraft { ProjectId = _web.Id, Name = "Design" }, Ct);
        _services.Notifier.Changed += (_, change) => _changes.Add(change);
    }

    public ValueTask DisposeAsync() => _services.DisposeAsync();

    private async Task<TaskItem> AddTaskAsync(
        string title,
        TaskItemStatus status = TaskItemStatus.Todo,
        DateOnly? due = null,
        string? description = null,
        string? requester = null,
        Topic? topic = null,
        TaskPriority priority = TaskPriority.Normal,
        params string[] tags)
    {
        _services.Time.Advance(TimeSpan.FromMinutes(1));
        return await _services.Tasks.CreateAsync(
            new TaskDraft { TopicId = (topic ?? _migration).Id, Title = title, Status = status, DueDate = due, Description = description, Requester = requester, Priority = priority, Tags = tags },
            Ct);
    }

    private async Task<FollowUp> AddFollowUpAsync(string title, DateTime occurredAt, FollowUpDatePrecision precision = FollowUpDatePrecision.Exact, string? description = null, Topic? topic = null)
    {
        _services.Time.Advance(TimeSpan.FromMinutes(1));
        return await _services.FollowUps.CreateAsync(
            new FollowUpDraft { TopicId = (topic ?? _migration).Id, Title = title, OccurredAt = occurredAt, Precision = precision, Description = description },
            Ct);
    }

    private static async Task<string> ErrorOfAsync(Func<Task> call)
        => (await Assert.ThrowsAsync<AssistantToolException>(call)).Message;

    private static ListTasksArgs NoFilter => new();

    // ---- list_tasks

    [Fact]
    public async Task ListTasks_ReturnsOpenTasks_InTheServiceOrder()
    {
        await AddTaskAsync("No date A");
        await AddTaskAsync("Due 20th", due: new DateOnly(2026, 12, 20));
        await AddTaskAsync("Done", TaskItemStatus.Done, due: new DateOnly(2026, 12, 1));
        await AddTaskAsync("Due 15th", due: new DateOnly(2026, 12, 15));
        await AddTaskAsync("Cancelled", TaskItemStatus.Cancelled);
        await AddTaskAsync("No date B", TaskItemStatus.Blocked);

        ListResult<TaskDto> result = await Tools.ListTasksAsync(NoFilter, Ct);

        Assert.Equal(["Due 15th", "Due 20th", "No date A", "No date B"], result.Items.Select(task => task.Title));
        Assert.Equal(4, result.Total);
        Assert.False(result.Truncated);
    }

    [Fact]
    public async Task ListTasks_IncludeClosed_ReturnsEveryTask_OpenFirst()
    {
        await AddTaskAsync("Done", TaskItemStatus.Done);
        await AddTaskAsync("Open");
        await AddTaskAsync("Cancelled", TaskItemStatus.Cancelled);

        ListResult<TaskDto> result = await Tools.ListTasksAsync(new ListTasksArgs { IncludeClosed = true }, Ct);

        Assert.Equal("Open", result.Items[0].Title);
        Assert.Equal(3, result.Total);
    }

    [Theory]
    [InlineData("done", "Done")]
    [InlineData("to_test", "To test")]
    [InlineData("In Progress", "In progress")]
    [InlineData("IN-PROGRESS", "In progress")]
    public async Task ListTasks_ByStatus_MatchesLooselyAndIncludesAskedClosedStatus(string status, string expectedTitle)
    {
        await AddTaskAsync("Done", TaskItemStatus.Done);
        await AddTaskAsync("To test", TaskItemStatus.ToTest);
        await AddTaskAsync("In progress", TaskItemStatus.InProgress);
        await AddTaskAsync("Todo");

        ListResult<TaskDto> result = await Tools.ListTasksAsync(new ListTasksArgs { Status = status }, Ct);

        Assert.Equal([expectedTitle], result.Items.Select(task => task.Title));
    }

    [Fact]
    public async Task ListTasks_ByProjectTopicPriorityAndTag()
    {
        await AddTaskAsync("Migrate", topic: _migration, priority: TaskPriority.Urgent, tags: ["erp", "client"]);
        await AddTaskAsync("Train", topic: _training, tags: ["erp"]);
        await AddTaskAsync("Draw", topic: _design, priority: TaskPriority.Urgent, tags: ["client"]);

        Assert.Equal(["Migrate", "Train"], await TitlesAsync(new ListTasksArgs { ProjectId = _erp.Id.ToString() }));
        Assert.Equal(["Train"], await TitlesAsync(new ListTasksArgs { TopicId = _training.Id.ToString() }));
        Assert.Equal(["Draw", "Migrate"], await TitlesAsync(new ListTasksArgs { Priority = "urgent" }));
        Assert.Equal(["Draw", "Migrate"], await TitlesAsync(new ListTasksArgs { Tag = " CLIENT " }));
        Assert.Equal(["Migrate"], await TitlesAsync(new ListTasksArgs { ProjectId = _erp.Id.ToString(), Tag = "client" }));
    }

    [Fact]
    public async Task ListTasks_Search_MatchesTitleDescriptionRequesterAndTags()
    {
        await AddTaskAsync("Invoice ACME");
        await AddTaskAsync("Call", description: "About the acme contract");
        await AddTaskAsync("Review", requester: "Acme legal");
        await AddTaskAsync("Tagged", tags: ["acme"]);
        await AddTaskAsync("Unrelated", description: "Nothing here");

        Assert.Equal(["Call", "Invoice ACME", "Review", "Tagged"], (await TitlesAsync(new ListTasksArgs { Search = "acme" })).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task ListTasks_CutsDescriptionsTo300Characters_GetTaskReturnsTheWholeOne()
    {
        string description = new('d', 1000);
        TaskItem task = await AddTaskAsync("A long", description: description);
        await AddTaskAsync("B short", description: "brief");

        ListResult<TaskDto> result = await Tools.ListTasksAsync(NoFilter, Ct);
        TaskDto full = await Tools.GetTaskAsync(task.Id.ToString(), Ct);

        Assert.Equal(300, result.Items[0].Description!.Length);
        Assert.EndsWith("…", result.Items[0].Description, StringComparison.Ordinal);
        Assert.True(result.Items[0].DescriptionTruncated);
        Assert.Equal("brief", result.Items[1].Description);
        Assert.False(result.Items[1].DescriptionTruncated);
        Assert.Equal(description, full.Description);
        Assert.False(full.DescriptionTruncated);
    }

    [Fact]
    public async Task ListTasks_ReturnsAtMost200_WithTheRealTotal()
    {
        for (int i = 0; i < 205; i++)
        {
            await AddTaskAsync($"Task {i:000}");
        }

        ListResult<TaskDto> result = await Tools.ListTasksAsync(NoFilter, Ct);

        Assert.Equal(200, result.Items.Count);
        Assert.Equal(205, result.Total);
        Assert.True(result.Truncated);
        Assert.Equal("Task 000", result.Items[0].Title);
        Assert.Equal("Task 199", result.Items[^1].Title);
    }

    // ---- get_task / create_task / update_task

    [Fact]
    public async Task GetTask_MapsEveryField_WithItsPlace()
    {
        TaskItem task = await AddTaskAsync("Prepare slides", TaskItemStatus.InProgress, new DateOnly(2026, 12, 18), "Ten slides", "Anna", _training, TaskPriority.High, "erp", "slides");

        TaskDto dto = await Tools.GetTaskAsync(task.Id.ToString("N"), Ct);

        Assert.Equal(
            new TaskDto(
                task.Id.ToString("D"), "Prepare slides", "General", "InProgress", "High", "Anna", "2026-12-18", dto.Tags, "Ten slides", false,
                _training.Id.ToString("D"), "Training", _erp.Id.ToString("D"), "ERP", "2026-12-13T09:01:00Z", null),
            dto);
        Assert.Equal(["erp", "slides"], dto.Tags);
    }

    [Fact]
    public async Task CreateTask_DefaultsToTodoAndNormal_IsVisibleThroughTheTaskService_AndNotifies()
    {
        TaskDto created = await Tools.CreateTaskAsync(new CreateTaskArgs { TopicId = _migration.Id.ToString(), Title = "  Book the room  " }, Ct);

        TaskItem stored = Assert.Single(await _services.Tasks.GetAllAsync(cancellationToken: Ct));
        Assert.Equal(created.Id, stored.Id.ToString("D"));
        Assert.Equal("Book the room", stored.Title);
        Assert.Equal((TaskItemStatus.Todo, TaskPriority.Normal), (stored.Status, stored.Priority));
        Assert.Equal(("Todo", "Normal", "Migration", "ERP"), (created.Status, created.Priority, created.Topic, created.Project));
        Assert.Empty(created.Tags);
        DataChangedEventArgs change = Assert.Single(_changes);
        Assert.Equal((DataEntityKind.Task, DataChangeKind.Created, stored.Id), (change.Entity, change.Change, change.Id));
    }

    [Fact]
    public async Task CreateTask_WithEveryField_NormalizesTheTags()
    {
        TaskDto created = await Tools.CreateTaskAsync(
            new CreateTaskArgs
            {
                TopicId = _design.Id.ToString(),
                Title = "Send minutes",
                Description = "To everyone",
                Status = "in_progress",
                Priority = "URGENT",
                Requester = "Marc",
                DueDate = "2026-12-14",
                Tags = [" Client ", "minutes", "client"],
            },
            Ct);

        Assert.Equal(("InProgress", "Urgent", "Marc", "2026-12-14", "To everyone"), (created.Status, created.Priority, created.Requester, created.DueDate, created.Description));
        Assert.Equal(["client", "minutes"], created.Tags);
        Assert.Equal((_design.Id.ToString("D"), "Design", _web.Id.ToString("D"), "Website"), (created.TopicId, created.Topic, created.ProjectId, created.Project));
    }

    [Fact]
    public async Task UpdateTask_NullLeavesFieldsUnchanged()
    {
        TaskItem task = await AddTaskAsync("Old title", TaskItemStatus.Waiting, new DateOnly(2026, 12, 20), "Notes", "Anna", tags: ["erp"]);

        TaskDto updated = await Tools.UpdateTaskAsync(new UpdateTaskArgs { TaskId = task.Id.ToString(), Title = "New title" }, Ct);

        TaskItem stored = (await _services.Tasks.GetAsync(task.Id, Ct))!;
        Assert.Equal(task with { Title = "New title", UpdatedAt = stored.UpdatedAt, Tags = stored.Tags }, stored);
        Assert.Equal(["erp"], stored.Tags);
        Assert.Equal("New title", updated.Title);
    }

    [Fact]
    public async Task UpdateTask_EmptyStringClearsTheClearableFields()
    {
        TaskItem task = await AddTaskAsync("Task", TaskItemStatus.Todo, new DateOnly(2026, 12, 20), "Notes", "Anna");

        TaskDto updated = await Tools.UpdateTaskAsync(new UpdateTaskArgs { TaskId = task.Id.ToString(), Description = "", Requester = "", DueDate = "" }, Ct);

        TaskItem stored = (await _services.Tasks.GetAsync(task.Id, Ct))!;
        Assert.Equal((null, null, null), (stored.Description, stored.Requester, stored.DueDate));
        Assert.Equal("Task", stored.Title);
        Assert.Equal((null, null, null), (updated.Description, updated.Requester, updated.DueDate));
    }

    [Fact]
    public async Task UpdateTask_Tags_AreReplaced_AndClearedWithAnEmptyList()
    {
        TaskItem task = await AddTaskAsync("Task", tags: ["erp", "client"]);

        TaskDto replaced = await Tools.UpdateTaskAsync(new UpdateTaskArgs { TaskId = task.Id.ToString(), Tags = ["urgent-fix"] }, Ct);
        TaskDto cleared = await Tools.UpdateTaskAsync(new UpdateTaskArgs { TaskId = task.Id.ToString(), Tags = [] }, Ct);

        Assert.Equal(["urgent-fix"], replaced.Tags);
        Assert.Empty(cleared.Tags);
        Assert.Empty((await _services.Tasks.GetAsync(task.Id, Ct))!.Tags);
    }

    [Fact]
    public async Task UpdateTask_TopicId_MovesTheTask()
    {
        TaskItem task = await AddTaskAsync("Wanders", topic: _migration);

        TaskDto moved = await Tools.UpdateTaskAsync(new UpdateTaskArgs { TaskId = task.Id.ToString(), TopicId = _design.Id.ToString() }, Ct);

        Assert.Equal((_design.Id.ToString("D"), "Design", "Website"), (moved.TopicId, moved.Topic, moved.Project));
        Assert.Equal(_design.Id, (await _services.Tasks.GetAsync(task.Id, Ct))!.TopicId);
    }

    [Fact]
    public async Task UpdateTask_ToDone_SetsTheCompletionTime()
    {
        TaskItem task = await AddTaskAsync("Finish");
        _services.Time.UtcNow = new DateTimeOffset(2026, 12, 13, 15, 30, 0, TimeSpan.Zero);

        TaskDto updated = await Tools.UpdateTaskAsync(new UpdateTaskArgs { TaskId = task.Id.ToString(), Status = "done" }, Ct);

        Assert.Equal("Done", updated.Status);
        Assert.Equal("2026-12-13T15:30:00Z", updated.CompletedAt);
    }

    [Fact]
    public async Task CreateTask_Kind_IsParsedLoosely_AndStored()
    {
        TaskDto created = await Tools.CreateTaskAsync(new CreateTaskArgs { TopicId = _migration.Id.ToString(), Title = "Call the supplier", Kind = "phone_call" }, Ct);

        Assert.Equal("PhoneCall", created.Kind);
        Assert.Equal(ActivityKind.PhoneCall, Assert.Single(await _services.Tasks.GetAllAsync(cancellationToken: Ct)).Kind);
    }

    [Fact]
    public async Task CreateTask_WithoutKind_IsGeneral()
    {
        TaskDto created = await Tools.CreateTaskAsync(new CreateTaskArgs { TopicId = _migration.Id.ToString(), Title = "Something" }, Ct);

        Assert.Equal("General", created.Kind);
    }

    [Fact]
    public async Task UnknownKind_ListsTheValidNames()
    {
        string task = await ErrorOfAsync(() => Tools.CreateTaskAsync(new CreateTaskArgs { TopicId = _migration.Id.ToString(), Title = "x", Kind = "nope" }, Ct));
        string followUp = await ErrorOfAsync(() => Tools.CreateFollowUpAsync(new CreateFollowUpArgs { TopicId = _migration.Id.ToString(), Title = "x", OccurredAt = "2026-12-01", Kind = "nope" }, Ct));

        Assert.Contains("Meeting", task, StringComparison.Ordinal);
        Assert.Contains("Meeting", followUp, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UpdateTask_KeepsTheKind_WithoutKind_AndChangesItWithOne()
    {
        TaskItem task = await _services.Tasks.CreateAsync(new TaskDraft { TopicId = _migration.Id, Title = "Visit", Kind = ActivityKind.ClientVisit }, Ct);

        TaskDto renamed = await Tools.UpdateTaskAsync(new UpdateTaskArgs { TaskId = task.Id.ToString(), Title = "Client visit" }, Ct);
        TaskDto changed = await Tools.UpdateTaskAsync(new UpdateTaskArgs { TaskId = task.Id.ToString(), Kind = "Bug" }, Ct);

        Assert.Equal("ClientVisit", renamed.Kind);
        Assert.Equal("Bug", changed.Kind);
        Assert.Equal(ActivityKind.Bug, (await _services.Tasks.GetAsync(task.Id, Ct))!.Kind);
    }

    [Fact]
    public async Task UnknownIds_AreReported()
    {
        Guid missing = new("0c0c0c0c-0000-0000-0000-000000000001");

        Assert.Equal($"No task has the id {missing:D}.", await ErrorOfAsync(() => Tools.GetTaskAsync(missing.ToString(), Ct)));
        Assert.Equal($"No task has the id {missing:D}.", await ErrorOfAsync(() => Tools.UpdateTaskAsync(new UpdateTaskArgs { TaskId = missing.ToString(), Title = "x" }, Ct)));
        Assert.Equal($"No follow-up has the id {missing:D}.", await ErrorOfAsync(() => Tools.GetFollowUpAsync(missing.ToString(), Ct)));
        Assert.Equal($"No follow-up has the id {missing:D}.", await ErrorOfAsync(() => Tools.UpdateFollowUpAsync(new UpdateFollowUpArgs { FollowUpId = missing.ToString() }, Ct)));
        Assert.Equal($"No follow-up has the id {missing:D}.", await ErrorOfAsync(() => Tools.AppendToFollowUpAsync(missing.ToString(), "text", Ct)));
        Assert.Equal("The topic does not exist.", await ErrorOfAsync(() => Tools.CreateTaskAsync(new CreateTaskArgs { TopicId = missing.ToString(), Title = "x" }, Ct)));
    }

    // ---- parsing errors

    [Fact]
    public async Task InvalidStatusAndPriority_ListTheValidNames()
    {
        string topic = _migration.Id.ToString();
        Assert.Equal(
            "Unknown status 'finished'. Valid values: Idea, Todo, InProgress, Waiting, Blocked, ToTest, Done, Cancelled.",
            await ErrorOfAsync(() => Tools.CreateTaskAsync(new CreateTaskArgs { TopicId = topic, Title = "x", Status = "finished" }, Ct)));
        Assert.Equal(
            "Unknown status 'finished'. Valid values: Idea, Todo, InProgress, Waiting, Blocked, ToTest, Done, Cancelled.",
            await ErrorOfAsync(() => Tools.ListTasksAsync(new ListTasksArgs { Status = "finished" }, Ct)));
        Assert.Equal(
            "Unknown priority 'critical'. Valid values: Low, Normal, High, Urgent.",
            await ErrorOfAsync(() => Tools.CreateTaskAsync(new CreateTaskArgs { TopicId = topic, Title = "x", Priority = "critical" }, Ct)));
    }

    [Fact]
    public async Task NumericEnumValues_AreRejected()
    {
        Assert.StartsWith(
            "Unknown status '2'.",
            await ErrorOfAsync(() => Tools.CreateTaskAsync(new CreateTaskArgs { TopicId = _migration.Id.ToString(), Title = "x", Status = "2" }, Ct)),
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("13/12/2026")]
    [InlineData("2026-13-01")]
    [InlineData("tomorrow")]
    [InlineData("2026-12-13T10:00")]
    public async Task InvalidDueDates_AreReported(string date)
    {
        Assert.Equal(
            $"'{date}' is not a valid due date: use the format yyyy-MM-dd.",
            await ErrorOfAsync(() => Tools.CreateTaskAsync(new CreateTaskArgs { TopicId = _migration.Id.ToString(), Title = "x", DueDate = date }, Ct)));
    }

    [Theory]
    [InlineData("12/11/2026")]
    [InlineData("2026-11-20T25:00")]
    [InlineData("2026-11-20T10")]
    [InlineData("yesterday")]
    public async Task InvalidOccurredAt_NamesBothForms(string date)
    {
        string error = await ErrorOfAsync(() => Tools.CreateFollowUpAsync(new CreateFollowUpArgs { TopicId = _migration.Id.ToString(), Title = "x", OccurredAt = date }, Ct));

        Assert.Equal($"'{date}' is not a valid date: use yyyy-MM-dd for a day, or yyyy-MM-ddTHH:mm for a local date and time.", error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-guid")]
    [InlineData("1234")]
    public async Task InvalidIds_AreReported(string id)
    {
        Assert.Equal($"'{id}' is not a valid task id.", await ErrorOfAsync(() => Tools.GetTaskAsync(id, Ct)));
        Assert.Equal($"'{id}' is not a valid follow-up id.", await ErrorOfAsync(() => Tools.GetFollowUpAsync(id, Ct)));
    }

    [Fact]
    public async Task InvalidFilterIds_AreReported()
    {
        Assert.Equal("'x' is not a valid project id.", await ErrorOfAsync(() => Tools.ListTasksAsync(new ListTasksArgs { ProjectId = "x" }, Ct)));
        Assert.Equal("'x' is not a valid topic id.", await ErrorOfAsync(() => Tools.ListFollowUpsAsync(new ListFollowUpsArgs { TopicId = "x" }, Ct)));
        Assert.Equal("'x' is not a valid project id.", await ErrorOfAsync(() => Tools.GetRemindersAsync("x", null, null, Ct)));
    }

    [Fact]
    public async Task CoreValidationErrors_AreRethrownWithTheirMessage()
    {
        AssistantToolException error = await Assert.ThrowsAsync<AssistantToolException>(
            () => Tools.CreateTaskAsync(new CreateTaskArgs { TopicId = _migration.Id.ToString(), Title = "   " }, Ct));

        Assert.IsType<DomainValidationException>(error.InnerException);
        Assert.Empty(await _services.Tasks.GetAllAsync(cancellationToken: Ct));
    }

    // ---- follow-ups

    [Theory]
    [InlineData("2026-11-20", false, "2026-11-20", "Day")]
    [InlineData("2026-11-20T14:30", false, "2026-11-20T14:30", "Exact")]
    [InlineData("2026-11-20 14:30", false, "2026-11-20T14:30", "Exact")]
    [InlineData("2026-11-20", true, "2026-11-20", "Approximate")]
    [InlineData("2026-11-20T14:30", true, "2026-11-20", "Approximate")]
    public async Task CreateFollowUp_TheWaysToWriteADate(string occurredAt, bool approximate, string expectedOccurredAt, string expectedPrecision)
    {
        FollowUpDto created = await Tools.CreateFollowUpAsync(
            new CreateFollowUpArgs { TopicId = _migration.Id.ToString(), Title = "Call", OccurredAt = occurredAt, Approximate = approximate },
            Ct);

        Assert.Equal((expectedOccurredAt, expectedPrecision), (created.OccurredAt, created.Precision));
        FollowUp stored = (await _services.FollowUps.GetAsync(Guid.Parse(created.Id), Ct))!;
        Assert.Equal(expectedPrecision, stored.Precision.ToString());
    }

    [Fact]
    public async Task CreateFollowUp_ApproximateDay_ReturnsTheDayAndApproximate()
    {
        FollowUpDto created = await Tools.CreateFollowUpAsync(
            new CreateFollowUpArgs { TopicId = _migration.Id.ToString(), Title = "Workshop", OccurredAt = "2026-11-20", Approximate = true, Description = "Notes" },
            Ct);

        Assert.Equal("2026-11-20", created.OccurredAt);
        Assert.Equal("Approximate", created.Precision);
        Assert.Equal(("Workshop", "Notes", "Migration", "ERP"), (created.Title, created.Description, created.Topic, created.Project));
    }

    [Fact]
    public async Task UpdateFollowUp_WithOccurredAt_RecomputesDateAndPrecision()
    {
        FollowUp followUp = await AddFollowUpAsync("Call", new DateTime(2026, 12, 1), FollowUpDatePrecision.Approximate);
        string id = followUp.Id.ToString();

        FollowUpDto exact = await Tools.UpdateFollowUpAsync(new UpdateFollowUpArgs { FollowUpId = id, OccurredAt = "2026-12-02T09:15" }, Ct);
        FollowUpDto day = await Tools.UpdateFollowUpAsync(new UpdateFollowUpArgs { FollowUpId = id, OccurredAt = "2026-12-03" }, Ct);
        FollowUpDto approximate = await Tools.UpdateFollowUpAsync(new UpdateFollowUpArgs { FollowUpId = id, OccurredAt = "2026-12-04T10:00", Approximate = true }, Ct);

        Assert.Equal(("2026-12-02T09:15", "Exact"), (exact.OccurredAt, exact.Precision));
        Assert.Equal(("2026-12-03", "Day"), (day.OccurredAt, day.Precision));
        Assert.Equal(("2026-12-04", "Approximate"), (approximate.OccurredAt, approximate.Precision));
    }

    [Fact]
    public async Task UpdateFollowUp_ApproximateTrueAlone_KeepsTheDay_AndDropsTheTime()
    {
        FollowUp followUp = await AddFollowUpAsync("Call", new DateTime(2026, 12, 5, 16, 45, 0));

        FollowUpDto updated = await Tools.UpdateFollowUpAsync(new UpdateFollowUpArgs { FollowUpId = followUp.Id.ToString(), Approximate = true }, Ct);

        Assert.Equal(("2026-12-05", "Approximate"), (updated.OccurredAt, updated.Precision));
    }

    [Fact]
    public async Task UpdateFollowUp_ApproximateFalseAlone_TurnsAnApproximateDayIntoADay()
    {
        FollowUp followUp = await AddFollowUpAsync("Call", new DateTime(2026, 12, 5), FollowUpDatePrecision.Approximate);

        FollowUpDto updated = await Tools.UpdateFollowUpAsync(new UpdateFollowUpArgs { FollowUpId = followUp.Id.ToString(), Approximate = false }, Ct);

        Assert.Equal(("2026-12-05", "Day"), (updated.OccurredAt, updated.Precision));
    }

    [Fact]
    public async Task UpdateFollowUp_ApproximateFalseAlone_LeavesAnExactDateUnchanged()
    {
        FollowUp followUp = await AddFollowUpAsync("Call", new DateTime(2026, 12, 5, 16, 45, 0));

        FollowUpDto updated = await Tools.UpdateFollowUpAsync(new UpdateFollowUpArgs { FollowUpId = followUp.Id.ToString(), Approximate = false }, Ct);

        Assert.Equal(("2026-12-05T16:45", "Exact"), (updated.OccurredAt, updated.Precision));
    }

    [Fact]
    public async Task CreateFollowUp_Kind_IsParsedLoosely_AndStored_AndDefaultsToGeneral()
    {
        FollowUpDto call = await Tools.CreateFollowUpAsync(
            new CreateFollowUpArgs { TopicId = _migration.Id.ToString(), Title = "Call", OccurredAt = "2026-12-01", Kind = "phone_call" },
            Ct);
        FollowUpDto note = await Tools.CreateFollowUpAsync(
            new CreateFollowUpArgs { TopicId = _migration.Id.ToString(), Title = "Note", OccurredAt = "2026-12-02" },
            Ct);

        Assert.Equal("PhoneCall", call.Kind);
        Assert.Equal("General", note.Kind);
        Assert.Equal(ActivityKind.PhoneCall, (await _services.FollowUps.GetAsync(Guid.Parse(call.Id), Ct))!.Kind);
    }

    [Fact]
    public async Task UpdateFollowUp_KeepsTheKind_WithoutKind_AndChangesItWithOne()
    {
        FollowUp followUp = await _services.FollowUps.CreateAsync(
            new FollowUpDraft { TopicId = _migration.Id, Title = "Visit", OccurredAt = new DateTime(2026, 12, 5), Kind = ActivityKind.ClientVisit },
            Ct);

        FollowUpDto renamed = await Tools.UpdateFollowUpAsync(new UpdateFollowUpArgs { FollowUpId = followUp.Id.ToString(), Title = "Site visit" }, Ct);
        FollowUpDto changed = await Tools.UpdateFollowUpAsync(new UpdateFollowUpArgs { FollowUpId = followUp.Id.ToString(), Kind = "Bug" }, Ct);

        Assert.Equal("ClientVisit", renamed.Kind);
        Assert.Equal("Bug", changed.Kind);
        Assert.Equal(ActivityKind.Bug, (await _services.FollowUps.GetAsync(followUp.Id, Ct))!.Kind);
    }

    [Fact]
    public async Task UpdateFollowUp_NullUnchanged_EmptyClears_TopicMoves()
    {
        FollowUp followUp = await AddFollowUpAsync("Call", new DateTime(2026, 12, 5, 16, 45, 0), description: "Body");
        string id = followUp.Id.ToString();

        FollowUpDto renamed = await Tools.UpdateFollowUpAsync(new UpdateFollowUpArgs { FollowUpId = id, Title = "Phone call" }, Ct);
        FollowUpDto cleared = await Tools.UpdateFollowUpAsync(new UpdateFollowUpArgs { FollowUpId = id, Description = "", TopicId = _design.Id.ToString() }, Ct);

        Assert.Equal(("Phone call", "Body", "2026-12-05T16:45", "Exact"), (renamed.Title, renamed.Description, renamed.OccurredAt, renamed.Precision));
        Assert.Null(cleared.Description);
        Assert.Equal(("Design", "Website"), (cleared.Topic, cleared.Project));
    }

    [Fact]
    public async Task ListFollowUps_NewestFirst_WithCutDescriptions()
    {
        await AddFollowUpAsync("Older", new DateTime(2026, 11, 1), description: new string('o', 500));
        await AddFollowUpAsync("Newer", new DateTime(2026, 12, 1), FollowUpDatePrecision.Day);

        ListResult<FollowUpDto> result = await Tools.ListFollowUpsAsync(new ListFollowUpsArgs(), Ct);

        Assert.Equal(["Newer", "Older"], result.Items.Select(followUp => followUp.Title));
        Assert.Equal(300, result.Items[1].Description!.Length);
        Assert.True(result.Items[1].DescriptionTruncated);
        Assert.Equal("2026-12-01", result.Items[0].OccurredAt);
    }

    [Fact]
    public async Task ListFollowUps_ByProjectTopicDatesAndSearch()
    {
        await AddFollowUpAsync("Kick-off", new DateTime(2026, 11, 3), topic: _migration);
        await AddFollowUpAsync("Session", new DateTime(2026, 11, 20), topic: _training, description: "Budget talk");
        await AddFollowUpAsync("Review", new DateTime(2026, 12, 2), topic: _design);

        Assert.Equal(["Session", "Kick-off"], await FollowUpTitlesAsync(new ListFollowUpsArgs { ProjectId = _erp.Id.ToString() }));
        Assert.Equal(["Session"], await FollowUpTitlesAsync(new ListFollowUpsArgs { TopicId = _training.Id.ToString() }));
        Assert.Equal(["Review", "Session"], await FollowUpTitlesAsync(new ListFollowUpsArgs { From = "2026-11-20" }));
        Assert.Equal(["Session", "Kick-off"], await FollowUpTitlesAsync(new ListFollowUpsArgs { To = "2026-11-30" }));
        Assert.Equal(["Session"], await FollowUpTitlesAsync(new ListFollowUpsArgs { Search = "budget" }));
    }

    [Fact]
    public async Task ListFollowUps_IncludeDescriptions_GivesThemWhole_AtMost50()
    {
        string body = new('b', 2_000);
        for (int i = 0; i < 55; i++)
        {
            await AddFollowUpAsync($"Note {i:00}", new DateTime(2026, 10, 1).AddDays(i), description: body);
        }

        ListResult<FollowUpDto> result = await Tools.ListFollowUpsAsync(new ListFollowUpsArgs { IncludeDescriptions = true }, Ct);

        Assert.Equal(AssistantToolService.MaxFullFollowUps, result.Items.Count);
        Assert.Equal(55, result.Total);
        Assert.True(result.Truncated);
        Assert.All(result.Items, followUp => Assert.Equal((body, false), (followUp.Description, followUp.DescriptionTruncated)));
        Assert.Equal("Note 54", result.Items[0].Title);
    }

    [Fact]
    public async Task GetFollowUp_ReturnsTheWholeDescription()
    {
        string body = new('m', 5_000);
        FollowUp followUp = await AddFollowUpAsync("Minutes", new DateTime(2026, 12, 10, 14, 0, 0), description: body, topic: _design);

        FollowUpDto got = await Tools.GetFollowUpAsync(followUp.Id.ToString(), Ct);

        Assert.Equal(body, got.Description);
        Assert.False(got.DescriptionTruncated);
        Assert.Equal(("2026-12-10T14:00", "Exact", "Design", "Website"), (got.OccurredAt, got.Precision, got.Topic, got.Project));
    }

    [Fact]
    public async Task AppendToFollowUp_AddsAtTheEnd()
    {
        FollowUp followUp = await AddFollowUpAsync("Minutes", new DateTime(2026, 12, 10), FollowUpDatePrecision.Day, description: "First part");

        await Tools.AppendToFollowUpAsync(followUp.Id.ToString(), "Second part", Ct);

        Assert.Equal("First part\n\nSecond part", (await _services.FollowUps.GetAsync(followUp.Id, Ct))!.Description?.ReplaceLineEndings("\n"));
    }

    // ---- reminders and tags

    [Fact]
    public async Task GetReminders_MapsTheEngine_AndFiltersByProjectTopicAndTag()
    {
        TaskItem overdue = await AddTaskAsync("Overdue", due: new DateOnly(2026, 12, 1), topic: _migration, tags: ["erp"]);
        await AddTaskAsync("Blocked", TaskItemStatus.Blocked, topic: _training);
        await AddTaskAsync("Web overdue", due: new DateOnly(2026, 12, 2), topic: _design, tags: ["client"]);

        ListResult<ReminderDto> all = await Tools.GetRemindersAsync(null, null, null, Ct);
        ReminderDto first = all.Items.First(reminder => reminder.Title == "Overdue");

        Assert.Equal(3, all.Total);
        Assert.Equal(
            new ReminderDto("TaskOverdue", first.Severity, "Overdue", first.Detail, "2026-12-01", overdue.Id.ToString("D"), _migration.Id.ToString("D"), "Migration", _erp.Id.ToString("D"), "ERP"),
            first);
        Assert.Equal(["Overdue", "Blocked"], (await Tools.GetRemindersAsync(_erp.Id.ToString(), null, null, Ct)).Items.Select(r => r.Title).OrderByDescending(t => t, StringComparer.Ordinal));
        Assert.Equal(["Blocked"], (await Tools.GetRemindersAsync(null, _training.Id.ToString(), null, Ct)).Items.Select(r => r.Title));
        Assert.Equal(["Web overdue"], (await Tools.GetRemindersAsync(null, null, "Client", Ct)).Items.Select(r => r.Title));
    }

    [Fact]
    public async Task ListTags_CountsTheTasksPerTag_MostUsedFirst()
    {
        await AddTaskAsync("One", tags: ["erp", "client"]);
        await AddTaskAsync("Two", tags: ["erp"]);
        await AddTaskAsync("Three", TaskItemStatus.Done, tags: ["erp", "archive"]);

        ListResult<TagDto> result = await Tools.ListTagsAsync(Ct);

        Assert.Equal([new TagDto("erp", 3), new TagDto("archive", 1), new TagDto("client", 1)], result.Items);
    }

    // ---- delete_tasks / delete_follow_ups

    [Fact]
    public async Task DeleteTasks_DeletesThem_ReturnsTheirTitles_AndReportsUnknownIds()
    {
        TaskItem keep = await AddTaskAsync("Keep");
        TaskItem first = await AddTaskAsync("First");
        TaskItem closed = await AddTaskAsync("Closed", TaskItemStatus.Done);
        Guid unknown = Guid.NewGuid();

        DeleteResult result = await Tools.DeleteTasksAsync([first.Id.ToString(), unknown.ToString(), closed.Id.ToString("N")], Ct);

        Assert.Equal([new DeletedItemDto(first.Id.ToString("D"), "First"), new DeletedItemDto(closed.Id.ToString("D"), "Closed")], result.Deleted);
        Assert.Equal([unknown.ToString("D")], result.NotFound);
        Assert.Equal([keep.Id], (await _services.Tasks.GetAllAsync(new TaskQuery { IncludeClosed = true }, Ct)).Select(task => task.Id));
    }

    [Fact]
    public async Task DeleteTasks_OneBadId_RejectsTheWholeCall()
    {
        TaskItem task = await AddTaskAsync("Stays");

        Assert.Equal("'oops' is not a valid task id.", await ErrorOfAsync(() => Tools.DeleteTasksAsync([task.Id.ToString(), "oops"], Ct)));
        Assert.NotNull(await _services.Tasks.GetAsync(task.Id, Ct));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task DeleteTasks_RejectsNoIdOrTooMany(int count)
    {
        string[] ids = [.. Enumerable.Range(0, count).Select(_ => Guid.NewGuid().ToString())];

        string error = await ErrorOfAsync(() => Tools.DeleteTasksAsync(ids, Ct));

        Assert.Equal(count == 0 ? "Give at least one task id." : "At most 100 task ids per call; split the request.", error);
    }

    [Fact]
    public async Task DeleteTasks_RejectsNull()
    {
        Assert.Equal("Give at least one task id.", await ErrorOfAsync(() => Tools.DeleteTasksAsync(null, Ct)));
    }

    [Fact]
    public async Task DeleteTasks_AcceptsOneHundredIds()
    {
        string[] ids = [.. Enumerable.Range(0, 100).Select(_ => Guid.NewGuid().ToString())];

        DeleteResult result = await Tools.DeleteTasksAsync(ids, Ct);

        Assert.Empty(result.Deleted);
        Assert.Equal(100, result.NotFound.Count);
    }

    [Fact]
    public async Task DeleteFollowUps_DeletesTheKnownOnes_AndReportsTheOthers()
    {
        FollowUp first = await AddFollowUpAsync("First", new DateTime(2026, 12, 1));
        FollowUp kept = await AddFollowUpAsync("Kept", new DateTime(2026, 12, 2));
        Guid unknown = Guid.NewGuid();

        DeleteResult result = await Tools.DeleteFollowUpsAsync([first.Id.ToString(), unknown.ToString(), first.Id.ToString()], Ct);

        Assert.Equal([new DeletedItemDto(first.Id.ToString("D"), "First")], result.Deleted);
        Assert.Equal([unknown.ToString("D")], result.NotFound);
        Assert.Equal([kept.Id], (await _services.FollowUps.GetAllAsync(cancellationToken: Ct)).Select(followUp => followUp.Id));
    }

    [Fact]
    public async Task DeleteFollowUps_Rejects101Ids()
    {
        string[] ids = [.. Enumerable.Range(0, 101).Select(_ => Guid.NewGuid().ToString())];

        Assert.Equal("At most 100 follow-up ids per call; split the request.", await ErrorOfAsync(() => Tools.DeleteFollowUpsAsync(ids, Ct)));
    }

    private async Task<string[]> TitlesAsync(ListTasksArgs args)
        => [.. (await Tools.ListTasksAsync(args, Ct)).Items.Select(task => task.Title)];

    private async Task<string[]> FollowUpTitlesAsync(ListFollowUpsArgs args)
        => [.. (await Tools.ListFollowUpsAsync(args, Ct)).Items.Select(followUp => followUp.Title)];
}
