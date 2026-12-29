using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Exchange;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Exchange;

public sealed class WorkspaceImportTests : IDisposable
{
    private static readonly DateTimeOffset Later = new(2026, 12, 15, 17, 30, 0, TimeSpan.Zero);

    private readonly InMemoryWorkTrackerStore _store = new();
    private readonly RecordingNotifier _notifier = new();
    private readonly DataWriteLock _writeLock = new();
    private readonly WorkspaceExchangeService _service;

    public WorkspaceImportTests()
    {
        _service = NewService(_store);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _writeLock.Dispose();

    [Fact]
    public async Task IntoAnEmptyStore_CreatesEverything_RenumberingPositionsInTheGivenOrder()
    {
        WorkspaceData sample = SampleWorkspace.Create();
        WorkspaceData data = sample with
        {
            Projects = [sample.Projects[0] with { SortOrder = 5 }, sample.Projects[1] with { SortOrder = 9 }],
            Topics = [sample.Topics[0] with { SortOrder = 3 }, sample.Topics[1] with { SortOrder = 7 }, sample.Topics[2] with { SortOrder = 4 }],
        };

        ImportResult result = await _service.ImportAsync(data, Ct);

        Assert.Equal(new ExchangeCounts(2, 3, 3, 3), result.Created);
        Assert.Equal(default, result.Updated);
        SampleWorkspace.AssertEqual(sample, await StoredAsync(_store));
        Assert.Equal(
            [
                .. sample.Projects.Select(p => (DataEntityKind.Project, DataChangeKind.Created, p.Id)),
                .. sample.Topics.Select(t => (DataEntityKind.Topic, DataChangeKind.Created, t.Id)),
                .. sample.Tasks.Select(t => (DataEntityKind.Task, DataChangeKind.Created, t.Id)),
                .. sample.FollowUps.Select(f => (DataEntityKind.FollowUp, DataChangeKind.Created, f.Id)),
            ],
            _notifier.Events);
    }

    [Fact]
    public async Task TheSameDataAgain_UpdatesEverything_AndChangesNothing()
    {
        WorkspaceData sample = SampleWorkspace.Create();
        await _service.ImportAsync(sample, Ct);
        WorkspaceData before = await StoredAsync(_store);
        _notifier.Clear();

        ImportResult result = await _service.ImportAsync(sample, Ct);

        Assert.Equal(default, result.Created);
        Assert.Equal(new ExchangeCounts(2, 3, 3, 3), result.Updated);
        SampleWorkspace.AssertEqual(before, await StoredAsync(_store));
        Assert.Equal(11, _notifier.Events.Count);
        Assert.All(_notifier.Events, e => Assert.Equal(DataChangeKind.Updated, e.Change));
    }

    [Fact]
    public async Task AnUpdate_ReplacesTheFields_AndKeepsTheStoredPosition()
    {
        WorkspaceData sample = SampleWorkspace.Create();
        await InsertAsync(sample with
        {
            Projects = [sample.Projects[0] with { SortOrder = 4 }, sample.Projects[1]],
            Topics = [sample.Topics[0] with { SortOrder = 2 }, sample.Topics[1], sample.Topics[2]],
        });
        Project erp = sample.Projects[0] with { Name = "ERP 2", Description = "New goals", IsArchived = true, SortOrder = 0, CreatedAt = Later, UpdatedAt = Later };
        Topic migration = sample.Topics[0] with { Name = "Moving", Description = null, IsArchived = true, SortOrder = 0, CreatedAt = Later, UpdatedAt = Later };
        TaskItem report = sample.Tasks[0] with
        {
            Title = "Rewrite the report",
            Status = TaskItemStatus.InProgress,
            Tags = ["new"],
            DueDate = new DateOnly(2027, 1, 15),
            CompletedAt = null,
            CreatedAt = Later,
            UpdatedAt = Later,
        };
        FollowUp call = sample.FollowUps[0] with { Title = "Second call", OccurredAt = new DateTime(2026, 12, 1, 9, 5, 0), CreatedAt = Later, UpdatedAt = Later };

        ImportResult result = await _service.ImportAsync(new WorkspaceData([erp], [migration], [report], [call]), Ct);

        Assert.Equal(new ExchangeCounts(1, 1, 1, 1), result.Updated);
        Assert.Equal(default, result.Created);
        Assert.Equal(erp with { SortOrder = 4 }, await _store.Projects.GetAsync(erp.Id, Ct));
        Assert.Equal(migration with { SortOrder = 2 }, await _store.Topics.GetAsync(migration.Id, Ct));
        TaskItem storedReport = (await _store.Tasks.GetAsync(report.Id, Ct))!;
        Assert.Equal(["new"], storedReport.Tags);
        Assert.Equal(report, storedReport with { Tags = report.Tags });
        Assert.Equal(call, await _store.FollowUps.GetAsync(call.Id, Ct));
    }

    [Fact]
    public async Task NewItems_GoAfterTheStoredOnes_InTheGivenOrder_AndAMovedTopicGoesLast()
    {
        Project a = Entities.Project("A", sortOrder: 0);
        Project b = Entities.Project("B", sortOrder: 3);
        Topic a1 = Entities.Topic(a.Id, "A1", sortOrder: 0);
        Topic a2 = Entities.Topic(a.Id, "A2", sortOrder: 5);
        Topic b1 = Entities.Topic(b.Id, "B1", sortOrder: 0);
        await InsertAsync(new WorkspaceData([a, b], [a1, a2, b1], [], []));
        Project newOne = Entities.Project("New one", sortOrder: 1);
        Project newTwo = Entities.Project("New two", sortOrder: 2);
        Topic t1 = Entities.Topic(a.Id, "T1", sortOrder: 0);
        Topic t2 = Entities.Topic(a.Id, "T2", sortOrder: 1);
        Topic moved = b1 with { ProjectId = a.Id, SortOrder = 2 };

        await _service.ImportAsync(new WorkspaceData([b, newTwo, a, newOne], [moved, t2, t1], [], []), Ct);

        Assert.Equal(0, (await _store.Projects.GetAsync(a.Id, Ct))!.SortOrder);
        Assert.Equal(3, (await _store.Projects.GetAsync(b.Id, Ct))!.SortOrder);
        Assert.Equal(4, (await _store.Projects.GetAsync(newOne.Id, Ct))!.SortOrder);
        Assert.Equal(5, (await _store.Projects.GetAsync(newTwo.Id, Ct))!.SortOrder);
        Assert.Equal(6, (await _store.Topics.GetAsync(t1.Id, Ct))!.SortOrder);
        Assert.Equal(7, (await _store.Topics.GetAsync(t2.Id, Ct))!.SortOrder);
        Topic storedMoved = (await _store.Topics.GetAsync(b1.Id, Ct))!;
        Assert.Equal(a.Id, storedMoved.ProjectId);
        Assert.Equal(8, storedMoved.SortOrder);
        Assert.Equal(a2, await _store.Topics.GetAsync(a2.Id, Ct));
    }

    [Fact]
    public async Task StoredItemsAbsentFromTheData_AreUntouched()
    {
        WorkspaceData sample = SampleWorkspace.Create();
        await InsertAsync(sample);
        WorkspaceData subset = new(
            [sample.Projects[1] with { Name = "Old things" }],
            [sample.Topics[2] with { Name = "Attic" }],
            [sample.Tasks[2] with { Title = "Throw away" }],
            []);

        await _service.ImportAsync(subset, Ct);

        WorkspaceData stored = await StoredAsync(_store);
        Assert.Equal(sample.Projects[0], stored.Projects[0]);
        Assert.Equal("Old things", stored.Projects[1].Name);
        Assert.Equal(sample.Topics.Take(2), stored.Topics.Take(2));
        Assert.Equal("Attic", stored.Topics[2].Name);
        Assert.Equal(sample.Tasks.Take(2).Select(t => t.Id), stored.Tasks.Take(2).Select(t => t.Id));
        Assert.Equal(sample.Tasks[1], stored.Tasks[1]);
        Assert.Equal("Throw away", stored.Tasks[2].Title);
        Assert.Equal(sample.FollowUps, stored.FollowUps);
    }

    [Fact]
    public async Task AProjectNameHeldByAnotherStoredProject_IsRefused_AndNothingIsWritten()
    {
        WorkspaceData sample = SampleWorkspace.Create();
        await InsertAsync(sample);
        WorkspaceData before = await StoredAsync(_store);
        Project clash = Entities.Project("erp");

        DomainValidationException error = await Assert.ThrowsAsync<DomainValidationException>(
            () => _service.ImportAsync(new WorkspaceData([clash], [], [], []), Ct));

        Assert.Equal(["A project named \"erp\" already exists."], error.Errors);
        SampleWorkspace.AssertEqual(before, await StoredAsync(_store));
        Assert.Empty(_notifier.Events);
    }

    [Fact]
    public async Task ATopicNameHeldInItsProject_IsRefused_AndNothingIsWritten()
    {
        WorkspaceData sample = SampleWorkspace.Create();
        await InsertAsync(sample);
        WorkspaceData before = await StoredAsync(_store);
        Topic clash = Entities.Topic(sample.Projects[0].Id, "MIGRATION");

        DomainValidationException error = await Assert.ThrowsAsync<DomainValidationException>(
            () => _service.ImportAsync(new WorkspaceData([sample.Projects[0] with { Name = "ERP 2" }], [clash], [], []), Ct));

        Assert.Equal(["A topic named \"MIGRATION\" already exists in the project \"ERP 2\"."], error.Errors);
        SampleWorkspace.AssertEqual(before, await StoredAsync(_store));
        Assert.Empty(_notifier.Events);
    }

    [Fact]
    public async Task TwoProjectsSwappingNames_AreNotRefused()
    {
        WorkspaceData sample = SampleWorkspace.Create();
        await InsertAsync(sample);

        await _service.ImportAsync(new WorkspaceData([sample.Projects[0] with { Name = "Legacy" }, sample.Projects[1] with { Name = "ERP" }], [], [], []), Ct);

        Assert.Equal("Legacy", (await _store.Projects.GetAsync(sample.Projects[0].Id, Ct))!.Name);
        Assert.Equal("ERP", (await _store.Projects.GetAsync(sample.Projects[1].Id, Ct))!.Name);
    }

    [Fact]
    public async Task AnUnclosedSelection_IsRefused_AndNothingIsWritten()
    {
        WorkspaceData sample = SampleWorkspace.Create();

        DomainValidationException error = await Assert.ThrowsAsync<DomainValidationException>(
            () => _service.ImportAsync(new WorkspaceData([], [sample.Topics[0]], [], []), Ct));

        Assert.Equal(["Topic \"Migration\": its project is missing."], error.Errors);
        Assert.Equal(0, (await StoredAsync(_store)).Count);
        Assert.Empty(_notifier.Events);
    }

    [Fact]
    public async Task AWriteFailureHalfWay_KeepsWhatWasWritten_AndImportingAgainFinishes()
    {
        WorkspaceData sample = SampleWorkspace.Create();
        FailingTaskStore failing = new(_store);
        WorkspaceExchangeService service = NewService(failing);

        await Assert.ThrowsAsync<StorageException>(() => service.ImportAsync(sample, Ct));

        WorkspaceData stored = await StoredAsync(_store);
        Assert.Equal(sample.Projects, stored.Projects);
        Assert.Equal(sample.Topics, stored.Topics);
        Assert.Empty(stored.Tasks);
        Assert.Empty(stored.FollowUps);
        Assert.Equal(
            [
                .. sample.Projects.Select(p => (DataEntityKind.Project, DataChangeKind.Created, p.Id)),
                .. sample.Topics.Select(t => (DataEntityKind.Topic, DataChangeKind.Created, t.Id)),
            ],
            _notifier.Events);

        ImportResult again = await service.ImportAsync(sample, Ct);

        Assert.Equal(new ExchangeCounts(0, 0, 3, 3), again.Created);
        Assert.Equal(new ExchangeCounts(2, 3, 0, 0), again.Updated);
        SampleWorkspace.AssertEqual(sample, await StoredAsync(_store));
    }

    [Fact]
    public async Task AnImport_WritesEachCollectionOnce_WhateverIsNewOrStored()
    {
        WorkspaceData sample = SampleWorkspace.Create();
        await _store.Tasks.InsertAsync(sample.Tasks[0], Ct);
        CountingStore counting = new(_store);

        ImportResult result = await NewService(counting).ImportAsync(sample, Ct);

        Assert.Equal((10, 1), (result.Created.Total, result.Updated.Total));
        Assert.Equal([1, 1, 1, 1], counting.Writes);
    }

    [Fact]
    public async Task FollowUpDates_AreStoredNormalized()
    {
        WorkspaceData sample = SampleWorkspace.Create();
        FollowUp withSeconds = sample.FollowUps[0] with { OccurredAt = new DateTime(2026, 12, 12, 14, 37, 45, 120) };
        FollowUp utcDay = sample.FollowUps[1] with { OccurredAt = new DateTime(2026, 12, 10, 18, 20, 0, DateTimeKind.Utc) };

        await _service.ImportAsync(sample with { FollowUps = [withSeconds, utcDay, sample.FollowUps[2]] }, Ct);

        DateTime exact = (await _store.FollowUps.GetAsync(withSeconds.Id, Ct))!.OccurredAt;
        DateTime day = (await _store.FollowUps.GetAsync(utcDay.Id, Ct))!.OccurredAt;
        Assert.Equal(new DateTime(2026, 12, 12, 14, 37, 0), exact);
        Assert.Equal(DateTimeKind.Unspecified, exact.Kind);
        Assert.Equal(new DateTime(2026, 12, 10), day);
        Assert.Equal(DateTimeKind.Unspecified, day.Kind);
    }

    [Fact]
    public async Task Import_WaitsForTheWriteLock()
    {
        // This store answers at once: without the lock, the call below would have used it before it returns.
        CountingStore store = new(_store);
        await _writeLock.WaitAsync(Ct);
        Task<ImportResult> importing = NewService(store).ImportAsync(SampleWorkspace.Create(), Ct);
        Assert.Equal(0, store.Calls);

        _writeLock.Release();

        Assert.Equal(11, (await importing).Created.Total);
        Assert.NotEqual(0, store.Calls);
    }

    internal static async Task<WorkspaceData> StoredAsync(IWorkTrackerStore store)
        => new(
            await store.Projects.GetAllAsync(Ct),
            await store.Topics.GetAllAsync(Ct),
            await store.Tasks.GetAllAsync(Ct),
            await store.FollowUps.GetAllAsync(Ct));

    private WorkspaceExchangeService NewService(IWorkTrackerStore store)
        => new(store, _writeLock, _notifier, NullLogger<WorkspaceExchangeService>.Instance);

    private async Task InsertAsync(WorkspaceData data)
    {
        foreach (Project project in data.Projects)
        {
            await _store.Projects.InsertAsync(project, Ct);
        }

        foreach (Topic topic in data.Topics)
        {
            await _store.Topics.InsertAsync(topic, Ct);
        }

        foreach (TaskItem task in data.Tasks)
        {
            await _store.Tasks.InsertAsync(task, Ct);
        }

        foreach (FollowUp followUp in data.FollowUps)
        {
            await _store.FollowUps.InsertAsync(followUp, Ct);
        }
    }

    /// <summary>A store whose task repository throws a <see cref="StorageException"/> on its first batch, and works afterwards.</summary>
    private sealed class FailingTaskStore(IWorkTrackerStore inner) : IWorkTrackerStore
    {
        public IProjectRepository Projects => inner.Projects;

        public ITopicRepository Topics => inner.Topics;

        public ITaskRepository Tasks { get; } = new FailingTaskRepository(inner.Tasks);

        public IFollowUpRepository FollowUps => inner.FollowUps;

        public Task InitializeAsync(CancellationToken cancellationToken = default) => inner.InitializeAsync(cancellationToken);

        public Task InsertAllAsync(WorkspaceData data, CancellationToken cancellationToken = default) => inner.InsertAllAsync(data, cancellationToken);

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FailingTaskRepository(ITaskRepository inner) : ITaskRepository
    {
        private bool _hasFailed;

        public Task<IReadOnlyList<TaskItem>> GetAllAsync(CancellationToken cancellationToken = default) => inner.GetAllAsync(cancellationToken);

        public Task<TaskItem?> GetAsync(Guid id, CancellationToken cancellationToken = default) => inner.GetAsync(id, cancellationToken);

        public Task InsertAsync(TaskItem item, CancellationToken cancellationToken = default)
            => inner.InsertAsync(item, cancellationToken);

        public Task<bool> UpdateAsync(TaskItem item, CancellationToken cancellationToken = default) => inner.UpdateAsync(item, cancellationToken);

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) => inner.DeleteAsync(id, cancellationToken);

        public Task InsertManyAsync(IReadOnlyCollection<TaskItem> items, CancellationToken cancellationToken = default) => inner.InsertManyAsync(items, cancellationToken);

        public Task<IReadOnlySet<Guid>> SaveManyAsync(IReadOnlyCollection<TaskItem> items, CancellationToken cancellationToken = default)
        {
            if (_hasFailed)
            {
                return inner.SaveManyAsync(items, cancellationToken);
            }

            _hasFailed = true;
            throw new StorageException("The disk is full.");
        }

        public Task<IReadOnlySet<Guid>> DeleteManyAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) => inner.DeleteManyAsync(ids, cancellationToken);

        public Task<IReadOnlyList<TaskItem>> GetByTopicAsync(Guid topicId, CancellationToken cancellationToken = default) => inner.GetByTopicAsync(topicId, cancellationToken);

        public Task<IReadOnlyList<TaskItem>> GetWithoutDescriptionAsync(bool includeClosed, CancellationToken cancellationToken = default) => inner.GetWithoutDescriptionAsync(includeClosed, cancellationToken);

        public Task<IReadOnlyList<TaskCount>> CountByTopicAsync(CancellationToken cancellationToken = default) => inner.CountByTopicAsync(cancellationToken);

        public Task<int> DeleteByTopicAsync(Guid topicId, CancellationToken cancellationToken = default) => inner.DeleteByTopicAsync(topicId, cancellationToken);
    }
}
