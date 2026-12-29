using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.UnitTests.Domain;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Services;

public sealed class TaskServiceTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Start = new(2026, 12, 13, 9, 0, 0, TimeSpan.Zero);

    private readonly InMemoryWorkTrackerStore _store = new();
    private readonly RecordingNotifier _notifier = new();
    private readonly FixedTimeProvider _time = new(Start);
    private readonly DataWriteLock _writeLock = new();
    private readonly TaskService _service;
    private readonly Project _project;
    private readonly Topic _topic;

    public TaskServiceTests()
    {
        _service = new TaskService(_store, _notifier, _time, _writeLock);
        _project = Entities.Project("ERP");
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
    public async Task Create_TrimsText_AndTurnsEmptyOptionalsIntoNull()
    {
        TaskItem task = await _service.CreateAsync(Draft("  Write the report  ") with { Requester = "   ", Description = "  " }, Ct);

        Assert.Equal("Write the report", task.Title);
        Assert.Null(task.Requester);
        Assert.Null(task.Description);
    }

    [Fact]
    public async Task Create_GivesATimeOrderedId()
    {
        TaskItem task = await _service.CreateAsync(Draft("Write the report"), Ct);

        Assert.Equal(7, task.Id.Version);
        Assert.Equal(Start.ToUnixTimeMilliseconds(), EntityIdTests.TimestampOf(task.Id));
    }

    [Fact]
    public async Task Create_TrimsRequester()
    {
        TaskItem task = await _service.CreateAsync(Draft("T") with { Requester = "  Alice " }, Ct);

        Assert.Equal("Alice", task.Requester);
    }

    [Fact]
    public async Task Create_SetsTimestamps_FromTheTimeProvider_AndDefaults()
    {
        TaskItem task = await _service.CreateAsync(Draft("T"), Ct);

        Assert.Equal(Start, task.CreatedAt);
        Assert.Equal(Start, task.UpdatedAt);
        Assert.Null(task.CompletedAt);
        Assert.Equal(TaskItemStatus.Todo, task.Status);
        Assert.Equal(TaskPriority.Normal, task.Priority);
        Assert.Equal(_topic.Id, task.TopicId);
        Assert.Empty(task.Tags);
        Assert.Equal(task, await _service.GetAsync(task.Id, Ct));
    }

    [Fact]
    public async Task Create_Done_SetsCompletedAt()
    {
        TaskItem task = await _service.CreateAsync(Draft("T") with { Status = TaskItemStatus.Done }, Ct);

        Assert.Equal(Start, task.CompletedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_RejectsAnEmptyTitle(string title)
    {
        await Assert.ThrowsAsync<DomainValidationException>(() => _service.CreateAsync(Draft(title), Ct));
    }

    [Fact]
    public async Task Create_AcceptsATitleOf200_AndRejects201()
    {
        await _service.CreateAsync(Draft(new string('t', 200)), Ct);

        await Assert.ThrowsAsync<DomainValidationException>(() => _service.CreateAsync(Draft(new string('t', 201)), Ct));
    }

    [Fact]
    public async Task Create_RejectsATooLongDescription()
    {
        await _service.CreateAsync(Draft("T") with { Description = new string('d', 20_000) }, Ct);

        await Assert.ThrowsAsync<DomainValidationException>(() => _service.CreateAsync(Draft("T") with { Description = new string('d', 20_001) }, Ct));
    }

    [Fact]
    public async Task Create_RejectsATooLongRequester()
    {
        await Assert.ThrowsAsync<DomainValidationException>(() => _service.CreateAsync(Draft("T") with { Requester = new string('r', 201) }, Ct));
    }

    [Fact]
    public async Task Create_RejectsAnUnknownTopic()
    {
        DomainValidationException error = await Assert.ThrowsAsync<DomainValidationException>(
            () => _service.CreateAsync(new TaskDraft { TopicId = Guid.NewGuid(), Title = "T" }, Ct));

        Assert.Equal(["The topic does not exist."], error.Errors);
    }

    [Fact]
    public async Task Create_InAnArchivedTopic_IsAccepted()
    {
        Topic archived = Entities.Topic(_project.Id, "Old", sortOrder: 1, isArchived: true);
        await _store.Topics.InsertAsync(archived, Ct);

        TaskItem task = await _service.CreateAsync(new TaskDraft { TopicId = archived.Id, Title = "Late" }, Ct);

        Assert.Equal(archived.Id, task.TopicId);
    }

    [Fact]
    public async Task Create_ListsEveryError()
    {
        DomainValidationException error = await Assert.ThrowsAsync<DomainValidationException>(() => _service.CreateAsync(
            new TaskDraft { TopicId = Guid.NewGuid(), Title = "", Requester = new string('r', 201), Tags = ["a,b"] }, Ct));

        Assert.Equal(4, error.Errors.Count);
        Assert.Equal(string.Join(" ", error.Errors), error.Message);
        Assert.Empty(await _service.GetAllAsync(cancellationToken: Ct));
        Assert.Empty(_notifier.Events);
    }

    [Fact]
    public async Task Create_RaisesCreated()
    {
        TaskItem task = await _service.CreateAsync(Draft("T"), Ct);

        Assert.Equal([(DataEntityKind.Task, DataChangeKind.Created, task.Id)], _notifier.Events);
    }

    [Fact]
    public async Task Create_And_Update_NormalizeTheTags()
    {
        TaskItem task = await _service.CreateAsync(Draft("T") with { Tags = [" ERP ", "Client", "erp", ""] }, Ct);
        Assert.Equal(["erp", "client"], task.Tags);

        TaskItem updated = await _service.UpdateAsync(task.Id, Draft("T") with { Tags = ["Urgent", " CLIENT "] }, Ct);
        Assert.Equal(["urgent", "client"], updated.Tags);

        TaskItem cleared = await _service.UpdateAsync(task.Id, Draft("T") with { Tags = [] }, Ct);
        Assert.Empty(cleared.Tags);
    }

    [Fact]
    public async Task Create_RejectsMoreThan20Tags()
    {
        await Assert.ThrowsAsync<DomainValidationException>(
            () => _service.CreateAsync(Draft("T") with { Tags = [.. Enumerable.Range(0, 21).Select(i => "t" + i)] }, Ct));
    }

    [Fact]
    public async Task Update_ReplacesFields_KeepsCreatedAt_AndRaisesUpdated()
    {
        TaskItem task = await _service.CreateAsync(Draft("T"), Ct);
        _time.Advance(TimeSpan.FromHours(1));
        _notifier.Clear();

        TaskItem updated = await _service.UpdateAsync(task.Id, Draft("New") with { Priority = TaskPriority.Urgent, DueDate = new DateOnly(2026, 12, 20) }, Ct);

        Assert.Equal("New", updated.Title);
        Assert.Equal(TaskPriority.Urgent, updated.Priority);
        Assert.Equal(new DateOnly(2026, 12, 20), updated.DueDate);
        Assert.Equal(Start, updated.CreatedAt);
        Assert.Equal(Start.AddHours(1), updated.UpdatedAt);
        Assert.Equal(updated, await _service.GetAsync(task.Id, Ct));
        Assert.Equal([(DataEntityKind.Task, DataChangeKind.Updated, task.Id)], _notifier.Events);
    }

    [Fact]
    public async Task Update_WithAnotherTopic_MovesTheTask()
    {
        Topic other = Entities.Topic(_project.Id, "Training", sortOrder: 1);
        await _store.Topics.InsertAsync(other, Ct);
        TaskItem task = await _service.CreateAsync(Draft("T"), Ct);

        TaskItem moved = await _service.UpdateAsync(task.Id, new TaskDraft { TopicId = other.Id, Title = "T" }, Ct);

        Assert.Equal(other.Id, moved.TopicId);
        await Assert.ThrowsAsync<DomainValidationException>(
            () => _service.UpdateAsync(task.Id, new TaskDraft { TopicId = Guid.NewGuid(), Title = "T" }, Ct));
    }

    [Fact]
    public async Task Update_ValidatesLikeCreate()
    {
        TaskItem task = await _service.CreateAsync(Draft("T"), Ct);

        await Assert.ThrowsAsync<DomainValidationException>(() => _service.UpdateAsync(task.Id, Draft(" "), Ct));
        Assert.Equal("T", (await _service.GetAsync(task.Id, Ct))!.Title);
    }

    [Fact]
    public async Task Create_And_Update_StoreTheKind()
    {
        TaskItem task = await _service.CreateAsync(Draft("Call the supplier") with { Kind = ActivityKind.PhoneCall }, Ct);
        Assert.Equal(ActivityKind.PhoneCall, task.Kind);
        Assert.Equal(ActivityKind.General, (await _service.CreateAsync(Draft("T"), Ct)).Kind);

        TaskItem updated = await _service.UpdateAsync(task.Id, Draft("Fix the printer") with { Kind = ActivityKind.Repair }, Ct);

        Assert.Equal(ActivityKind.Repair, updated.Kind);
        Assert.Equal(ActivityKind.Repair, (await _service.GetAsync(task.Id, Ct))!.Kind);
    }

    [Fact]
    public async Task Create_And_Update_RejectAnUnknownKind()
    {
        DomainValidationException created = await Assert.ThrowsAsync<DomainValidationException>(
            () => _service.CreateAsync(Draft("T") with { Kind = (ActivityKind)999 }, Ct));
        TaskItem task = await _service.CreateAsync(Draft("T"), Ct);
        DomainValidationException updated = await Assert.ThrowsAsync<DomainValidationException>(
            () => _service.UpdateAsync(task.Id, Draft("T") with { Kind = (ActivityKind)999 }, Ct));

        Assert.Contains("The kind is not valid.", created.Message, StringComparison.Ordinal);
        Assert.Contains("The kind is not valid.", updated.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SetStatus_KeepsTheKind()
    {
        TaskItem task = await _service.CreateAsync(Draft("T") with { Kind = ActivityKind.Bug }, Ct);

        TaskItem done = await _service.SetStatusAsync(task.Id, TaskItemStatus.Done, Ct);

        Assert.Equal(ActivityKind.Bug, done.Kind);
    }

    [Fact]
    public async Task UnknownId_Throws_KeyNotFound()
    {
        Guid unknown = Guid.NewGuid();

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.UpdateAsync(unknown, Draft("T"), Ct));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.SetStatusAsync(unknown, TaskItemStatus.Done, Ct));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.DeleteAsync(unknown, Ct));
        Assert.Null(await _service.GetAsync(unknown, Ct));
    }

    [Fact]
    public async Task SetStatus_Done_SetsCompletedAt_AndLeavingDone_ClearsIt()
    {
        TaskItem task = await _service.CreateAsync(Draft("T"), Ct);
        _time.Advance(TimeSpan.FromMinutes(5));

        TaskItem done = await _service.SetStatusAsync(task.Id, TaskItemStatus.Done, Ct);
        Assert.Equal(Start.AddMinutes(5), done.CompletedAt);
        Assert.Equal(Start.AddMinutes(5), done.UpdatedAt);

        _time.Advance(TimeSpan.FromMinutes(5));
        TaskItem stillDone = await _service.SetStatusAsync(task.Id, TaskItemStatus.Done, Ct);
        Assert.Equal(Start.AddMinutes(5), stillDone.CompletedAt);

        TaskItem reopened = await _service.SetStatusAsync(task.Id, TaskItemStatus.InProgress, Ct);
        Assert.Null(reopened.CompletedAt);
    }

    [Fact]
    public async Task Update_ToDone_SetsCompletedAt()
    {
        TaskItem task = await _service.CreateAsync(Draft("T"), Ct);
        _time.Advance(TimeSpan.FromMinutes(1));

        TaskItem done = await _service.UpdateAsync(task.Id, Draft("T") with { Status = TaskItemStatus.Done }, Ct);

        Assert.Equal(Start.AddMinutes(1), done.CompletedAt);
    }

    [Fact]
    public async Task Delete_RemovesTheTask_AndRaisesDeleted()
    {
        TaskItem task = await _service.CreateAsync(Draft("T"), Ct);
        _notifier.Clear();

        await _service.DeleteAsync(task.Id, Ct);

        Assert.Null(await _service.GetAsync(task.Id, Ct));
        Assert.Equal([(DataEntityKind.Task, DataChangeKind.Deleted, task.Id)], _notifier.Events);
    }

    [Fact]
    public async Task ParallelCreates_AreAllStored()
    {
        await Task.WhenAll(Enumerable.Range(0, 50).Select(i => _service.CreateAsync(Draft($"T{i}"), Ct)));

        Assert.Equal(50, (await _service.GetAllAsync(cancellationToken: Ct)).Count);
        Assert.Equal(50, _notifier.Events.Count);
    }

    [Fact]
    public async Task DeleteMany_WritesOnce()
    {
        TaskItem a = await _service.CreateAsync(Draft("A"), Ct);
        TaskItem b = await _service.CreateAsync(Draft("B"), Ct);
        CountingStore counting = new(_store);

        await new TaskService(counting, _notifier, _time, _writeLock).DeleteManyAsync([a.Id, b.Id], Ct);

        Assert.Equal(1, counting.Writes.Sum());
    }

    [Fact]
    public async Task DeleteMany_DeletesTheKnownIds_IgnoresUnknownAndDuplicates_AndCountsThem()
    {
        TaskItem a = await _service.CreateAsync(Draft("A"), Ct);
        TaskItem b = await _service.CreateAsync(Draft("B"), Ct);
        TaskItem kept = await _service.CreateAsync(Draft("Kept"), Ct);
        _notifier.Clear();

        int deleted = await _service.DeleteManyAsync([a.Id, Guid.NewGuid(), b.Id, a.Id], Ct);

        Assert.Equal(2, deleted);
        Assert.Equal([kept.Id], (await _service.GetAllAsync(cancellationToken: Ct)).Select(t => t.Id));
        Assert.Equal(
            [(DataEntityKind.Task, DataChangeKind.Deleted, a.Id), (DataEntityKind.Task, DataChangeKind.Deleted, b.Id)],
            _notifier.Events);
    }

    [Fact]
    public async Task DeleteMany_WithNoId_DoesNothing()
    {
        await _service.CreateAsync(Draft("A"), Ct);
        _notifier.Clear();

        Assert.Equal(0, await _service.DeleteManyAsync([], Ct));
        Assert.Equal(0, await _service.DeleteManyAsync([Guid.NewGuid()], Ct));

        Assert.Single(await _service.GetAllAsync(cancellationToken: Ct));
        Assert.Empty(_notifier.Events);
    }

    [Fact]
    public async Task DeleteMany_RejectsNull()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => _service.DeleteManyAsync(null!, Ct));
    }

    [Theory]
    [InlineData(TaskItemStatus.Done, true)]
    [InlineData(TaskItemStatus.Cancelled, true)]
    [InlineData(TaskItemStatus.Idea, false)]
    [InlineData(TaskItemStatus.Todo, false)]
    [InlineData(TaskItemStatus.InProgress, false)]
    [InlineData(TaskItemStatus.Waiting, false)]
    [InlineData(TaskItemStatus.Blocked, false)]
    [InlineData(TaskItemStatus.ToTest, false)]
    public void IsClosed_IsTrueOnlyForDoneAndCancelled(TaskItemStatus status, bool expected)
    {
        Assert.Equal(expected, status.IsClosed());
    }

    [Fact]
    public async Task GetAll_FiltersByTopicAndProject()
    {
        Project other = Entities.Project("Web", sortOrder: 1);
        Topic otherTopic = Entities.Topic(other.Id, "Design");
        Topic sibling = Entities.Topic(_project.Id, "Training", sortOrder: 1);
        await _store.Projects.InsertAsync(other, Ct);
        await _store.Topics.InsertAsync(otherTopic, Ct);
        await _store.Topics.InsertAsync(sibling, Ct);
        await _service.CreateAsync(Draft("Here"), Ct);
        await _service.CreateAsync(new TaskDraft { TopicId = sibling.Id, Title = "Sibling" }, Ct);
        await _service.CreateAsync(new TaskDraft { TopicId = otherTopic.Id, Title = "Elsewhere" }, Ct);

        Assert.Equal(["Here"], await TitlesAsync(new TaskQuery { TopicId = _topic.Id }));
        Assert.Equal(["Here", "Sibling"], await TitlesAsync(new TaskQuery { ProjectId = _project.Id }));
        Assert.Equal(["Elsewhere"], await TitlesAsync(new TaskQuery { ProjectId = other.Id }));
    }

    [Fact]
    public async Task GetAll_FiltersByStatusPriorityTagAndSearch()
    {
        await _service.CreateAsync(Draft("Blocked one") with { Status = TaskItemStatus.Blocked }, Ct);
        await _service.CreateAsync(Draft("Urgent one") with { Priority = TaskPriority.Urgent, Tags = ["Client"] }, Ct);
        await _service.CreateAsync(Draft("Plain") with { Requester = "Alice", Description = "About the budget" }, Ct);
        await _service.CreateAsync(Draft("Done one") with { Status = TaskItemStatus.Done, Tags = ["client"] }, Ct);

        Assert.Equal(["Blocked one"], await TitlesAsync(new TaskQuery { Status = TaskItemStatus.Blocked }));
        Assert.Equal(["Done one"], await TitlesAsync(new TaskQuery { Status = TaskItemStatus.Done }));
        Assert.Equal(["Urgent one"], await TitlesAsync(new TaskQuery { Priority = TaskPriority.Urgent }));
        Assert.Equal(["Urgent one"], await TitlesAsync(new TaskQuery { Tag = "  CLIENT " }));
        Assert.Equal(["Urgent one", "Done one"], await TitlesAsync(new TaskQuery { Tag = "client", IncludeClosed = true }));
        Assert.Equal(["Plain"], await TitlesAsync(new TaskQuery { Search = "alice" }));
        Assert.Equal(["Plain"], await TitlesAsync(new TaskQuery { Search = "BUDGET" }));
        Assert.Equal(["Urgent one"], await TitlesAsync(new TaskQuery { Search = "clie" }));
        Assert.Equal(["Blocked one"], await TitlesAsync(new TaskQuery { Search = "blocked" }));
    }

    [Fact]
    public async Task GetAll_LeavesClosedTasksOut_UnlessAsked()
    {
        await _service.CreateAsync(Draft("Open"), Ct);
        await _service.CreateAsync(Draft("Done") with { Status = TaskItemStatus.Done }, Ct);
        await _service.CreateAsync(Draft("Cancelled") with { Status = TaskItemStatus.Cancelled }, Ct);

        Assert.Equal(["Open"], await TitlesAsync(null));
        Assert.Equal(["Open", "Cancelled", "Done"], await TitlesAsync(new TaskQuery { IncludeClosed = true }));
    }

    [Fact]
    public async Task GetAll_TaskUnderAnArchivedTopic_IsAbsent_UnlessIncludeArchived()
    {
        Topic archived = Entities.Topic(_project.Id, "Archived", sortOrder: 1, isArchived: true);
        await _store.Topics.InsertAsync(archived, Ct);
        await _service.CreateAsync(Draft("Visible"), Ct);
        await _service.CreateAsync(new TaskDraft { TopicId = archived.Id, Title = "Hidden" }, Ct);

        Assert.Equal(["Visible"], await TitlesAsync(null));
        Assert.Equal(["Hidden", "Visible"], await TitlesAsync(new TaskQuery { IncludeArchived = true }));
        Assert.Equal(["Hidden"], await TitlesAsync(new TaskQuery { TopicId = archived.Id }));
    }

    [Fact]
    public async Task GetAll_TaskUnderAnArchivedProject_IsAbsent_UnlessIncludeArchived()
    {
        Project archived = Entities.Project("Old", sortOrder: 1, isArchived: true);
        Topic topic = Entities.Topic(archived.Id, "Inside");
        await _store.Projects.InsertAsync(archived, Ct);
        await _store.Topics.InsertAsync(topic, Ct);
        await _service.CreateAsync(new TaskDraft { TopicId = topic.Id, Title = "Hidden" }, Ct);

        Assert.Empty(await TitlesAsync(null));
        Assert.Empty(await TitlesAsync(new TaskQuery { ProjectId = archived.Id }));
        Assert.Equal(["Hidden"], await TitlesAsync(new TaskQuery { ProjectId = archived.Id, IncludeArchived = true }));
    }

    [Fact]
    public async Task GetAll_OrdersOpenFirst_ThenDueDate_ThenPriority_ThenTitle()
    {
        await _service.CreateAsync(Draft("closed early") with { Status = TaskItemStatus.Done, DueDate = new DateOnly(2026, 1, 1) }, Ct);
        await _service.CreateAsync(Draft("no date") with { Priority = TaskPriority.Urgent }, Ct);
        await _service.CreateAsync(Draft("late") with { DueDate = new DateOnly(2026, 12, 31) }, Ct);
        await _service.CreateAsync(Draft("b soon low") with { DueDate = new DateOnly(2026, 12, 15), Priority = TaskPriority.Low }, Ct);
        await _service.CreateAsync(Draft("soon high") with { DueDate = new DateOnly(2026, 12, 15), Priority = TaskPriority.High }, Ct);
        await _service.CreateAsync(Draft("A soon low") with { DueDate = new DateOnly(2026, 12, 15), Priority = TaskPriority.Low }, Ct);

        Assert.Equal(
            ["soon high", "A soon low", "b soon low", "late", "no date", "closed early"],
            await TitlesAsync(new TaskQuery { IncludeClosed = true }));
    }

    [Fact]
    public async Task GetTags_CountsEveryTask_MostUsedFirst_ThenByTag()
    {
        await _service.CreateAsync(Draft("a") with { Tags = ["erp", "client"] }, Ct);
        await _service.CreateAsync(Draft("b") with { Tags = ["client"], Status = TaskItemStatus.Done }, Ct);
        await _service.CreateAsync(Draft("c") with { Tags = ["budget", "erp"] }, Ct);
        await _service.CreateAsync(Draft("d") with { Tags = ["zeta"] }, Ct);

        Assert.Equal(
            [new TagUsage("client", 2), new TagUsage("erp", 2), new TagUsage("budget", 1), new TagUsage("zeta", 1)],
            await _service.GetTagsAsync(Ct));
    }

    private TaskDraft Draft(string title) => new() { TopicId = _topic.Id, Title = title };

    private async Task<IReadOnlyList<string>> TitlesAsync(TaskQuery? query)
        => [.. (await _service.GetAllAsync(query, Ct)).Select(t => t.Title)];
}
