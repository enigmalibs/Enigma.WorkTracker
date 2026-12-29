using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Exchange;
using Enigma.WorkTracker.Core.Storage;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Storage;

/// <summary>
/// The behaviour every <see cref="IWorkTrackerStore"/> must have. A derived class supplies a store over fresh
/// data (<see cref="CreateStoreAsync"/>) and a second store over the same data (<see cref="ReopenStoreAsync"/>).
/// </summary>
public abstract class WorkTrackerStoreContractTests
{
    protected static readonly DateTimeOffset Created = new(2026, 12, 13, 8, 30, 15, 123, TimeSpan.FromHours(1));
    protected static readonly DateTimeOffset Updated = new(2026, 12, 14, 17, 5, 7, 456, TimeSpan.Zero);

    protected const string TrickyText = "Ünïcödé — émoji 🚀👍🏽, \"double\" and 'single' quotes,\nline breaks\r\nand a tab\t; DROP TABLE tasks; --";

    private static readonly IReadOnlyList<string> NoTags = [];

    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    protected abstract Task<IWorkTrackerStore> CreateStoreAsync();

    protected abstract Task<IWorkTrackerStore> ReopenStoreAsync();

    [Fact]
    public async Task Project_RoundTrip_WithOptionalFieldsNull_AndWithEveryField()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        Project minimal = MinimalProject();
        Project full = FullProject();

        await store.Projects.InsertAsync(minimal, Ct);
        await store.Projects.InsertAsync(full, Ct);

        Assert.Equal(minimal, await store.Projects.GetAsync(minimal.Id, Ct));
        Assert.Equal(full, await store.Projects.GetAsync(full.Id, Ct));
    }

    [Fact]
    public async Task Topic_RoundTrip_WithOptionalFieldsNull_AndWithEveryField()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        Topic minimal = MinimalTopic();
        Topic full = FullTopic();

        await store.Topics.InsertAsync(minimal, Ct);
        await store.Topics.InsertAsync(full, Ct);

        Assert.Equal(minimal, await store.Topics.GetAsync(minimal.Id, Ct));
        Assert.Equal(full, await store.Topics.GetAsync(full.Id, Ct));
    }

    [Fact]
    public async Task Task_RoundTrip_WithOptionalFieldsNull_AndNoTag()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        TaskItem task = MinimalTask();

        await store.Tasks.InsertAsync(task, Ct);

        TaskItem? stored = await store.Tasks.GetAsync(task.Id, Ct);
        AssertSameTask(task, stored);
        Assert.Empty(stored!.Tags);
    }

    [Fact]
    public async Task Task_RoundTrip_WithEveryField_AndFiveTags()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        TaskItem task = FullTask();

        await store.Tasks.InsertAsync(task, Ct);

        AssertSameTask(task, await store.Tasks.GetAsync(task.Id, Ct));
        Assert.Equal(5, task.Tags.Count);
    }

    [Fact]
    public async Task Task_EveryStatusAndPriority_RoundTrips()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        List<TaskItem> tasks = [];
        foreach (TaskItemStatus status in Enum.GetValues<TaskItemStatus>())
        {
            foreach (TaskPriority priority in Enum.GetValues<TaskPriority>())
            {
                tasks.Add(MinimalTask() with { Status = status, Priority = priority, Title = $"{status} {priority}" });
            }
        }

        foreach (TaskItem task in tasks)
        {
            await store.Tasks.InsertAsync(task, Ct);
        }

        foreach (TaskItem task in tasks)
        {
            AssertSameTask(task, await store.Tasks.GetAsync(task.Id, Ct));
        }
    }

    [Fact]
    public async Task FollowUp_RoundTrip_WithOptionalFieldsNull_AndWithEveryField()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        FollowUp minimal = MinimalFollowUp();
        FollowUp full = FullFollowUp();

        await store.FollowUps.InsertAsync(minimal, Ct);
        await store.FollowUps.InsertAsync(full, Ct);

        Assert.Equal(minimal, await store.FollowUps.GetAsync(minimal.Id, Ct));
        Assert.Equal(full, await store.FollowUps.GetAsync(full.Id, Ct));
    }

    [Fact]
    public async Task Kind_RoundTrips_ForTasksAndFollowUps()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        TaskItem task = MinimalTask() with { Kind = ActivityKind.Meeting };
        FollowUp followUp = MinimalFollowUp() with { Kind = ActivityKind.ClientVisit };

        await store.Tasks.InsertAsync(task, Ct);
        await store.FollowUps.InsertAsync(followUp, Ct);

        Assert.Equal(ActivityKind.Meeting, (await store.Tasks.GetAsync(task.Id, Ct))!.Kind);
        Assert.Equal(ActivityKind.ClientVisit, (await store.FollowUps.GetAsync(followUp.Id, Ct))!.Kind);
    }

    [Theory]
    [InlineData(FollowUpDatePrecision.Exact, 14, 37)]
    [InlineData(FollowUpDatePrecision.Day, 0, 0)]
    [InlineData(FollowUpDatePrecision.Approximate, 0, 0)]
    public async Task FollowUp_EachPrecision_RoundTrips(FollowUpDatePrecision precision, int hour, int minute)
    {
        await using IWorkTrackerStore store = await OpenAsync();
        FollowUp followUp = MinimalFollowUp() with { Precision = precision, OccurredAt = new DateTime(2026, 12, 12, hour, minute, 0) };

        await store.FollowUps.InsertAsync(followUp, Ct);

        FollowUp? stored = await store.FollowUps.GetAsync(followUp.Id, Ct);
        Assert.Equal(followUp, stored);
        Assert.Equal(DateTimeKind.Unspecified, stored!.OccurredAt.Kind);
    }

    [Fact]
    public async Task FollowUp_DescriptionOf500000Characters_RoundTrips()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        string description = string.Concat(Enumerable.Repeat("Ligne é🚀\n", 50_000));
        FollowUp followUp = MinimalFollowUp() with { Description = description };
        Assert.Equal(500_000, description.Length);

        await store.FollowUps.InsertAsync(followUp, Ct);

        Assert.Equal(description, (await store.FollowUps.GetAsync(followUp.Id, Ct))!.Description);
    }

    [Fact]
    public async Task TrickyText_RoundTrips_InEveryEntity()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        Project project = MinimalProject() with { Name = "Prøjet 🚀 \"x\"", Description = TrickyText };
        Topic topic = MinimalTopic() with { Name = "Sujet l'été", Description = TrickyText };
        TaskItem task = MinimalTask() with { Title = "Tâche 'quoted' \"twice\"", Description = TrickyText, Requester = "Zoë 👩‍💻", Tags = ["été", "🚀", "a\"b"] };
        FollowUp followUp = MinimalFollowUp() with { Title = "Réunion\tplan", Description = TrickyText };

        await store.Projects.InsertAsync(project, Ct);
        await store.Topics.InsertAsync(topic, Ct);
        await store.Tasks.InsertAsync(task, Ct);
        await store.FollowUps.InsertAsync(followUp, Ct);

        Assert.Equal(project, await store.Projects.GetAsync(project.Id, Ct));
        Assert.Equal(topic, await store.Topics.GetAsync(topic.Id, Ct));
        AssertSameTask(task, await store.Tasks.GetAsync(task.Id, Ct));
        Assert.Equal(followUp, await store.FollowUps.GetAsync(followUp.Id, Ct));
    }

    [Fact]
    public async Task Get_UnknownId_ReturnsNull()
    {
        await using IWorkTrackerStore store = await OpenAsync();

        Assert.Null(await store.Projects.GetAsync(Guid.NewGuid(), Ct));
        Assert.Null(await store.Topics.GetAsync(Guid.NewGuid(), Ct));
        Assert.Null(await store.Tasks.GetAsync(Guid.NewGuid(), Ct));
        Assert.Null(await store.FollowUps.GetAsync(Guid.NewGuid(), Ct));
    }

    [Fact]
    public async Task Update_ReplacesTheItem_InEveryRepository()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        Project project = MinimalProject();
        Topic topic = MinimalTopic();
        TaskItem task = MinimalTask();
        FollowUp followUp = MinimalFollowUp();
        await store.Projects.InsertAsync(project, Ct);
        await store.Topics.InsertAsync(topic, Ct);
        await store.Tasks.InsertAsync(task, Ct);
        await store.FollowUps.InsertAsync(followUp, Ct);
        Project changedProject = FullProject() with { Id = project.Id };
        Topic changedTopic = FullTopic() with { Id = topic.Id };
        TaskItem changedTask = FullTask() with { Id = task.Id };
        FollowUp changedFollowUp = FullFollowUp() with { Id = followUp.Id };

        Assert.True(await store.Projects.UpdateAsync(changedProject, Ct));
        Assert.True(await store.Topics.UpdateAsync(changedTopic, Ct));
        Assert.True(await store.Tasks.UpdateAsync(changedTask, Ct));
        Assert.True(await store.FollowUps.UpdateAsync(changedFollowUp, Ct));

        Assert.Equal([changedProject], await store.Projects.GetAllAsync(Ct));
        Assert.Equal([changedTopic], await store.Topics.GetAllAsync(Ct));
        AssertSameTask(changedTask, Assert.Single(await store.Tasks.GetAllAsync(Ct)));
        Assert.Equal([changedFollowUp], await store.FollowUps.GetAllAsync(Ct));
    }

    [Fact]
    public async Task Update_And_Delete_OfAnUnknownId_ReturnFalse()
    {
        await using IWorkTrackerStore store = await OpenAsync();

        Assert.False(await store.Projects.UpdateAsync(MinimalProject(), Ct));
        Assert.False(await store.Topics.UpdateAsync(MinimalTopic(), Ct));
        Assert.False(await store.Tasks.UpdateAsync(MinimalTask(), Ct));
        Assert.False(await store.FollowUps.UpdateAsync(MinimalFollowUp(), Ct));
        Assert.False(await store.Projects.DeleteAsync(Guid.NewGuid(), Ct));
        Assert.False(await store.Topics.DeleteAsync(Guid.NewGuid(), Ct));
        Assert.False(await store.Tasks.DeleteAsync(Guid.NewGuid(), Ct));
        Assert.False(await store.FollowUps.DeleteAsync(Guid.NewGuid(), Ct));
        Assert.Empty(await store.Projects.GetAllAsync(Ct));
        Assert.Empty(await store.Tasks.GetAllAsync(Ct));
    }

    [Fact]
    public async Task Delete_RemovesTheItem_InEveryRepository()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        Project keptProject = MinimalProject();
        Project removedProject = FullProject();
        Topic keptTopic = MinimalTopic();
        Topic removedTopic = FullTopic();
        TaskItem keptTask = MinimalTask();
        TaskItem removedTask = FullTask();
        FollowUp keptFollowUp = MinimalFollowUp();
        FollowUp removedFollowUp = FullFollowUp();
        await store.Projects.InsertAsync(keptProject, Ct);
        await store.Projects.InsertAsync(removedProject, Ct);
        await store.Topics.InsertAsync(keptTopic, Ct);
        await store.Topics.InsertAsync(removedTopic, Ct);
        await store.Tasks.InsertAsync(keptTask, Ct);
        await store.Tasks.InsertAsync(removedTask, Ct);
        await store.FollowUps.InsertAsync(keptFollowUp, Ct);
        await store.FollowUps.InsertAsync(removedFollowUp, Ct);

        Assert.True(await store.Projects.DeleteAsync(removedProject.Id, Ct));
        Assert.True(await store.Topics.DeleteAsync(removedTopic.Id, Ct));
        Assert.True(await store.Tasks.DeleteAsync(removedTask.Id, Ct));
        Assert.True(await store.FollowUps.DeleteAsync(removedFollowUp.Id, Ct));

        Assert.Null(await store.Projects.GetAsync(removedProject.Id, Ct));
        Assert.Equal([keptProject], await store.Projects.GetAllAsync(Ct));
        Assert.Equal([keptTopic], await store.Topics.GetAllAsync(Ct));
        AssertSameTask(keptTask, Assert.Single(await store.Tasks.GetAllAsync(Ct)));
        Assert.Equal([keptFollowUp], await store.FollowUps.GetAllAsync(Ct));
    }

    [Fact]
    public async Task Insert_DuplicateId_ThrowsStorageException()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        Project project = MinimalProject() with { Name = "A" };
        await store.Projects.InsertAsync(project, Ct);

        await Assert.ThrowsAsync<StorageException>(() => store.Projects.InsertAsync(project with { Name = "B" }, Ct));
        Assert.Equal("A", (await store.Projects.GetAsync(project.Id, Ct))!.Name);
    }

    [Fact]
    public async Task Batches_InsertSaveAndDelete_InEveryRepository()
    {
        await using (IWorkTrackerStore store = await OpenAsync())
        {
            await CheckBatchesAsync(store.Projects, i => MinimalProject() with { Name = $"P{i}", CreatedAt = Created.AddMinutes(i) }, item => item with { Description = "changed" }, item => item.Id);
            await CheckBatchesAsync(store.Topics, i => MinimalTopic() with { Name = $"T{i}", CreatedAt = Created.AddMinutes(i) }, item => item with { Description = "changed" }, item => item.Id);
            await CheckBatchesAsync(store.Tasks, i => MinimalTask() with { Title = $"Task {i}", Tags = NoTags, CreatedAt = Created.AddMinutes(i) }, item => item with { Description = "changed" }, item => item.Id);
            await CheckBatchesAsync(store.FollowUps, i => MinimalFollowUp() with { Title = $"F{i}", CreatedAt = Created.AddMinutes(i) }, item => item with { Description = "changed" }, item => item.Id);
        }

        await using IWorkTrackerStore reopened = await ReopenStoreAsync();
        await reopened.InitializeAsync(Ct);
        Assert.Equal(["P1", "P3"], (await reopened.Projects.GetAllAsync(Ct)).Select(p => p.Name));
        Assert.Equal(["F1", "F3"], (await reopened.FollowUps.GetAllAsync(Ct)).Select(f => f.Title));
    }

    private static async Task CheckBatchesAsync<T>(IRepository<T> repository, Func<int, T> create, Func<T, T> change, Func<T, Guid> idOf)
        where T : class
    {
        T[] items = [.. Enumerable.Range(0, 4).Select(create)];

        await repository.InsertManyAsync([items[0], items[1]], Ct);
        Assert.Equal([idOf(items[0]), idOf(items[1])], (await repository.GetAllAsync(Ct)).Select(idOf));

        IReadOnlySet<Guid> inserted = await repository.SaveManyAsync([items[2], change(items[1]), items[3]], Ct);
        Assert.Equal([idOf(items[2]), idOf(items[3])], items.Select(idOf).Where(inserted.Contains));
        Assert.Equal(2, inserted.Count);
        Assert.Equal(items.Select(idOf), (await repository.GetAllAsync(Ct)).Select(idOf));

        IReadOnlySet<Guid> deleted = await repository.DeleteManyAsync([idOf(items[2]), Guid.NewGuid(), idOf(items[0]), idOf(items[0])], Ct);
        Assert.Equal([idOf(items[0]), idOf(items[2])], items.Select(idOf).Where(deleted.Contains));
        Assert.Equal(2, deleted.Count);
        Assert.Equal([idOf(items[1]), idOf(items[3])], (await repository.GetAllAsync(Ct)).Select(idOf));

        await repository.InsertManyAsync([], Ct);
        Assert.Empty(await repository.SaveManyAsync([], Ct));
        Assert.Empty(await repository.DeleteManyAsync([], Ct));
    }

    [Fact]
    public async Task ABatchThatFails_LeavesTheCollectionAsItWas()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        Project stored = MinimalProject() with { Name = "Stored" };
        await store.Projects.InsertAsync(stored, Ct);

        await Assert.ThrowsAsync<StorageException>(
            () => store.Projects.InsertManyAsync([MinimalProject() with { Name = "New" }, stored with { Name = "Again" }], Ct));

        Assert.Equal([stored], await store.Projects.GetAllAsync(Ct));
    }

    [Fact]
    public async Task InsertAll_AddsEveryCollection()
    {
        await using (IWorkTrackerStore store = await OpenAsync())
        {
            await store.InsertAllAsync(new WorkspaceData([FullProject()], [FullTopic(), MinimalTopic()], [FullTask()], [FullFollowUp()]), Ct);
            Assert.Equal((1, 2, 1, 1), await CountAsync(store));
        }

        await using IWorkTrackerStore reopened = await ReopenStoreAsync();
        await reopened.InitializeAsync(Ct);
        Assert.Equal((1, 2, 1, 1), await CountAsync(reopened));
    }

    [Fact]
    public async Task InsertAll_ThatFailsInTheLastCollection_AddsNothing_AndCanBeTriedAgain()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        FollowUp followUp = MinimalFollowUp();
        WorkspaceData data = new([MinimalProject()], [MinimalTopic()], [MinimalTask()], [followUp]);

        await Assert.ThrowsAsync<StorageException>(() => store.InsertAllAsync(data with { FollowUps = [followUp, followUp] }, Ct));
        Assert.Equal((0, 0, 0, 0), await CountAsync(store));

        await store.InsertAllAsync(data, Ct);
        Assert.Equal((1, 1, 1, 1), await CountAsync(store));
    }

    [Fact]
    public async Task InsertAll_CancelledInTheLastCollection_AddsNothing()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        using CancellationTokenSource cancelled = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        ListThatCancels<FollowUp> followUps = new([MinimalFollowUp(), MinimalFollowUp()], cancelled);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => store.InsertAllAsync(new WorkspaceData([MinimalProject()], [MinimalTopic()], [MinimalTask()], followUps), cancelled.Token));

        Assert.Equal((0, 0, 0, 0), await CountAsync(store));
    }

    private static async Task<(int Projects, int Topics, int Tasks, int FollowUps)> CountAsync(IWorkTrackerStore store)
        => ((await store.Projects.GetAllAsync(Ct)).Count, (await store.Topics.GetAllAsync(Ct)).Count, (await store.Tasks.GetAllAsync(Ct)).Count, (await store.FollowUps.GetAllAsync(Ct)).Count);

    /// <summary>Cancels when its items are read: the moment the store works on them.</summary>
    private sealed class ListThatCancels<T>(IReadOnlyList<T> items, CancellationTokenSource source) : IReadOnlyList<T>
    {
        public int Count => items.Count;

        public T this[int index] => items[index];

        public IEnumerator<T> GetEnumerator()
        {
            source.Cancel();
            return items.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    [Fact]
    public async Task ACancelledBatch_LeavesTheCollectionAsItWas()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        Project stored = MinimalProject() with { Name = "Stored" };
        await store.Projects.InsertAsync(stored, Ct);
        using CancellationTokenSource cancelled = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => store.Projects.InsertManyAsync([MinimalProject()], cancelled.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => store.Projects.SaveManyAsync([stored with { Name = "Changed" }], cancelled.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => store.Projects.DeleteManyAsync([stored.Id], cancelled.Token));

        Assert.Equal([stored], await store.Projects.GetAllAsync(Ct));
    }

    /// <summary>
    /// Items are created in time order, as the services create them: a SQL table has no insertion order, so
    /// the SQL store lists by <c>created_at</c>, which then matches the order the JSON store keeps.
    /// </summary>
    [Fact]
    public async Task GetAll_KeepsTheInsertionOrder_InEveryRepository()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        Project[] projects = [.. Enumerable.Range(0, 5).Select(i => MinimalProject() with { Name = $"P{i}", CreatedAt = Created.AddMinutes(i) })];
        Topic[] topics = [.. Enumerable.Range(0, 5).Select(i => MinimalTopic() with { Name = $"T{i}", CreatedAt = Created.AddMinutes(i) })];
        TaskItem[] tasks = [.. Enumerable.Range(0, 5).Select(i => MinimalTask() with { Title = $"Task {i}", CreatedAt = Created.AddMinutes(i) })];
        FollowUp[] followUps = [.. Enumerable.Range(0, 5).Select(i => MinimalFollowUp() with { Title = $"F{i}", CreatedAt = Created.AddMinutes(i) })];
        for (int i = 0; i < 5; i++)
        {
            await store.Projects.InsertAsync(projects[i], Ct);
            await store.Topics.InsertAsync(topics[i], Ct);
            await store.Tasks.InsertAsync(tasks[i], Ct);
            await store.FollowUps.InsertAsync(followUps[i], Ct);
        }

        Assert.Equal(projects.Select(p => p.Id), (await store.Projects.GetAllAsync(Ct)).Select(p => p.Id));
        Assert.Equal(topics.Select(t => t.Id), (await store.Topics.GetAllAsync(Ct)).Select(t => t.Id));
        Assert.Equal(tasks.Select(t => t.Id), (await store.Tasks.GetAllAsync(Ct)).Select(t => t.Id));
        Assert.Equal(followUps.Select(f => f.Id), (await store.FollowUps.GetAllAsync(Ct)).Select(f => f.Id));
    }

    [Fact]
    public async Task ByParent_GivesOnlyItsChildren_Complete_InCreationOrder()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        Guid parent = Guid.NewGuid();
        Topic[] topics = [FullTopic() with { ProjectId = parent }, FullTopic() with { ProjectId = parent, CreatedAt = Created.AddMinutes(1) }];
        TaskItem[] tasks = [FullTask() with { TopicId = parent }, FullTask() with { TopicId = parent, CreatedAt = Created.AddMinutes(1) }];
        FollowUp[] followUps = [FullFollowUp() with { TopicId = parent }, FullFollowUp() with { TopicId = parent, CreatedAt = Created.AddMinutes(1) }];
        await store.InsertAllAsync(new WorkspaceData([], [topics[0], FullTopic(), topics[1]], [tasks[0], FullTask(), tasks[1]], [followUps[0], FullFollowUp(), followUps[1]]), Ct);

        Assert.Equal(topics, await store.Topics.GetByProjectAsync(parent, Ct));
        Assert.Equal(followUps, await store.FollowUps.GetByTopicAsync(parent, Ct));
        IReadOnlyList<TaskItem> found = await store.Tasks.GetByTopicAsync(parent, Ct);
        Assert.Equal(2, found.Count);
        AssertSameTask(tasks[0], found[0]);
        AssertSameTask(tasks[1], found[1]);
        Assert.Empty(await store.Topics.GetByProjectAsync(Guid.NewGuid(), Ct));
        Assert.Empty(await store.Tasks.GetByTopicAsync(Guid.NewGuid(), Ct));
        Assert.Empty(await store.FollowUps.GetByTopicAsync(Guid.NewGuid(), Ct));
    }

    [Fact]
    public async Task TasksWithoutDescription_AreComplete_ButForTheDescription()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        TaskItem[] tasks = [.. Enum.GetValues<TaskItemStatus>().Select((status, i) => FullTask() with { Status = status, CreatedAt = Created.AddMinutes(i) })];
        await store.Tasks.InsertManyAsync(tasks, Ct);

        IReadOnlyList<TaskItem> all = await store.Tasks.GetWithoutDescriptionAsync(includeClosed: true, Ct);
        IReadOnlyList<TaskItem> open = await store.Tasks.GetWithoutDescriptionAsync(includeClosed: false, Ct);

        Assert.Equal(tasks.Length, all.Count);
        Assert.All(all.Zip(tasks), pair => AssertSameTask(pair.Second with { Description = null }, pair.First));
        Assert.Equal(tasks.Where(task => !task.Status.IsClosed()).Select(task => task.Id), open.Select(task => task.Id));
        Assert.NotNull((await store.Tasks.GetAsync(tasks[0].Id, Ct))!.Description);
    }

    [Fact]
    public async Task Counts_ArePerTopic_AndPerStatusForTheTasks()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        Guid a = Guid.NewGuid();
        Guid b = Guid.NewGuid();
        TaskItem[] tasks =
        [
            MinimalTask() with { TopicId = a, Status = TaskItemStatus.Todo },
            MinimalTask() with { TopicId = a, Status = TaskItemStatus.Todo },
            MinimalTask() with { TopicId = a, Status = TaskItemStatus.Done },
            MinimalTask() with { TopicId = b, Status = TaskItemStatus.Todo },
        ];
        Assert.Empty(await store.Tasks.CountByTopicAsync(Ct));
        Assert.Empty(await store.FollowUps.CountByTopicAsync(Ct));

        await store.Tasks.InsertManyAsync(tasks, Ct);
        await store.FollowUps.InsertManyAsync([MinimalFollowUp() with { TopicId = b }, MinimalFollowUp() with { TopicId = b }], Ct);

        IReadOnlyList<TaskCount> counts = await store.Tasks.CountByTopicAsync(Ct);
        Assert.Equal(3, counts.Count);
        Assert.Contains(new TaskCount(a, TaskItemStatus.Todo, 2), counts);
        Assert.Contains(new TaskCount(a, TaskItemStatus.Done, 1), counts);
        Assert.Contains(new TaskCount(b, TaskItemStatus.Todo, 1), counts);
        Assert.Equal(new Dictionary<Guid, int> { [b] = 2 }, await store.FollowUps.CountByTopicAsync(Ct));
    }

    [Fact]
    public async Task DeleteByProject_RemovesOnlyThatProjectsTopics_AndCountsThem()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        Guid projectId = Guid.NewGuid();
        Topic first = MinimalTopic() with { ProjectId = projectId };
        Topic other = MinimalTopic();
        Topic second = MinimalTopic() with { ProjectId = projectId };
        await store.Topics.InsertAsync(first, Ct);
        await store.Topics.InsertAsync(other, Ct);
        await store.Topics.InsertAsync(second, Ct);

        Assert.Equal(2, await store.Topics.DeleteByProjectAsync(projectId, Ct));
        Assert.Equal(0, await store.Topics.DeleteByProjectAsync(projectId, Ct));

        Assert.Equal([other], await store.Topics.GetAllAsync(Ct));
    }

    [Fact]
    public async Task DeleteByTopic_RemovesOnlyThatTopicsTasks_AndCountsThem()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        Guid topicId = Guid.NewGuid();
        TaskItem first = MinimalTask() with { TopicId = topicId };
        TaskItem other = MinimalTask();
        TaskItem second = FullTask() with { TopicId = topicId };
        await store.Tasks.InsertAsync(first, Ct);
        await store.Tasks.InsertAsync(other, Ct);
        await store.Tasks.InsertAsync(second, Ct);

        Assert.Equal(2, await store.Tasks.DeleteByTopicAsync(topicId, Ct));
        Assert.Equal(0, await store.Tasks.DeleteByTopicAsync(topicId, Ct));

        AssertSameTask(other, Assert.Single(await store.Tasks.GetAllAsync(Ct)));
    }

    [Fact]
    public async Task DeleteByTopic_RemovesOnlyThatTopicsFollowUps_AndCountsThem()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        Guid topicId = Guid.NewGuid();
        FollowUp first = MinimalFollowUp() with { TopicId = topicId };
        FollowUp other = MinimalFollowUp();
        FollowUp second = FullFollowUp() with { TopicId = topicId };
        await store.FollowUps.InsertAsync(first, Ct);
        await store.FollowUps.InsertAsync(other, Ct);
        await store.FollowUps.InsertAsync(second, Ct);

        Assert.Equal(2, await store.FollowUps.DeleteByTopicAsync(topicId, Ct));
        Assert.Equal(0, await store.FollowUps.DeleteByTopicAsync(topicId, Ct));

        Assert.Equal([other], await store.FollowUps.GetAllAsync(Ct));
    }

    [Fact]
    public async Task Data_SurvivesAReopen()
    {
        Project project = FullProject();
        Topic topic = FullTopic() with { ProjectId = project.Id };
        TaskItem task = FullTask() with { TopicId = topic.Id };
        FollowUp followUp = FullFollowUp() with { TopicId = topic.Id };
        await using (IWorkTrackerStore store = await OpenAsync())
        {
            await store.Projects.InsertAsync(project, Ct);
            await store.Topics.InsertAsync(topic, Ct);
            await store.Tasks.InsertAsync(task, Ct);
            await store.FollowUps.InsertAsync(followUp, Ct);
        }

        await using IWorkTrackerStore reopened = await ReopenStoreAsync();
        await reopened.InitializeAsync(Ct);

        Assert.Equal(project, await reopened.Projects.GetAsync(project.Id, Ct));
        Assert.Equal(topic, await reopened.Topics.GetAsync(topic.Id, Ct));
        AssertSameTask(task, await reopened.Tasks.GetAsync(task.Id, Ct));
        Assert.Equal(followUp, await reopened.FollowUps.GetAsync(followUp.Id, Ct));
    }

    [Fact]
    public async Task ParallelInserts_AreAllPersisted()
    {
        TaskItem[] tasks = [.. Enumerable.Range(0, 50).Select(i => MinimalTask() with { Title = $"Task {i}" })];
        await using (IWorkTrackerStore store = await OpenAsync())
        {
            await Task.WhenAll(tasks.Select(t => store.Tasks.InsertAsync(t, Ct)));
            Assert.Equal(50, (await store.Tasks.GetAllAsync(Ct)).Count);
        }

        await using IWorkTrackerStore reopened = await ReopenStoreAsync();
        await reopened.InitializeAsync(Ct);
        Assert.Equal(tasks.Select(t => t.Id).Order(), (await reopened.Tasks.GetAllAsync(Ct)).Select(t => t.Id).Order());
    }

    [Fact]
    public async Task InitializeTwice_IsHarmless()
    {
        await using IWorkTrackerStore store = await OpenAsync();
        Project project = MinimalProject();
        await store.Projects.InsertAsync(project, Ct);

        await store.InitializeAsync(Ct);

        Assert.Equal(project, await store.Projects.GetAsync(project.Id, Ct));
    }

    /// <summary>Record equality compares <see cref="TaskItem.Tags"/> by reference; compare the tags by value, in order.</summary>
    protected static void AssertSameTask(TaskItem expected, TaskItem? actual)
    {
        Assert.NotNull(actual);
        Assert.Equal(expected.Tags, actual.Tags);
        Assert.Equal(expected with { Tags = NoTags }, actual with { Tags = NoTags });
    }

    protected static Project MinimalProject() => new()
    {
        Id = Guid.NewGuid(),
        Name = "Minimal",
        CreatedAt = Created,
        UpdatedAt = Created,
    };

    protected static Project FullProject() => new()
    {
        Id = Guid.NewGuid(),
        Name = "Full project — ünïcode",
        Description = "# Goals\n\n- one\n- two",
        SortOrder = 7,
        IsArchived = true,
        CreatedAt = Created,
        UpdatedAt = Updated,
    };

    protected static Topic MinimalTopic() => new()
    {
        Id = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
        Name = "Minimal",
        CreatedAt = Created,
        UpdatedAt = Created,
    };

    protected static Topic FullTopic() => new()
    {
        Id = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
        Name = "Full topic",
        Description = "Scope:\n\n1. first\n2. second",
        SortOrder = 3,
        IsArchived = true,
        CreatedAt = Created,
        UpdatedAt = Updated,
    };

    protected static TaskItem MinimalTask() => new()
    {
        Id = Guid.NewGuid(),
        TopicId = Guid.NewGuid(),
        Title = "Minimal",
        CreatedAt = Created,
        UpdatedAt = Created,
    };

    protected static TaskItem FullTask() => new()
    {
        Id = Guid.NewGuid(),
        TopicId = Guid.NewGuid(),
        Title = "Full task — with ünïcode, \"quotes\" and 'apostrophes'",
        Description = "# Heading\n\n- item one\n- item two\n\n```cs\nvar x = 1;\n```",
        Status = TaskItemStatus.ToTest,
        Priority = TaskPriority.Urgent,
        Requester = "Alice (client)",
        DueDate = new DateOnly(2026, 12, 31),
        Tags = ["erp", "client", "budget", "q1-2027", "été"],
        CreatedAt = Created,
        UpdatedAt = Updated,
        CompletedAt = Updated,
    };

    protected static FollowUp MinimalFollowUp() => new()
    {
        Id = Guid.NewGuid(),
        TopicId = Guid.NewGuid(),
        OccurredAt = new DateTime(2026, 12, 13, 0, 0, 0),
        Precision = FollowUpDatePrecision.Day,
        Title = "Minimal",
        CreatedAt = Created,
        UpdatedAt = Created,
    };

    protected static FollowUp FullFollowUp() => new()
    {
        Id = Guid.NewGuid(),
        TopicId = Guid.NewGuid(),
        OccurredAt = new DateTime(2026, 12, 12, 14, 37, 0),
        Precision = FollowUpDatePrecision.Exact,
        Title = "Full follow-up",
        Description = "## Notes\n\nLine with trailing spaces  \nNext line",
        CreatedAt = Created,
        UpdatedAt = Updated,
    };

    private async Task<IWorkTrackerStore> OpenAsync()
    {
        IWorkTrackerStore store = await CreateStoreAsync();
        await store.InitializeAsync(Ct);
        return store;
    }
}
