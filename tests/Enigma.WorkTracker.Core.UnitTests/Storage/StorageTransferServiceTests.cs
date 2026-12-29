using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.Storage.Json;
using Enigma.WorkTracker.Core.Storage.Sql;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Core.UnitTests.Storage.Sql;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Storage;

public sealed class StorageTransferServiceTests : IDisposable
{
    private static readonly DateTimeOffset Created = new(2026, 12, 13, 8, 0, 0, 250, TimeSpan.Zero);

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "worktracker-transfer-" + Guid.NewGuid().ToString("N"));

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public async Task JsonToSqlite_AndBack_PreservesEverything()
    {
        Data data = Sample();
        await using JsonWorkTrackerStore json = NewJson("json");
        await json.InitializeAsync(Ct);
        await data.InsertIntoAsync(json);
        await using SqlWorkTrackerStore sqlite = NewSqlite();
        await sqlite.InitializeAsync(Ct);

        await new StorageTransferService().CopyAllAsync(json, sqlite, Ct);
        await data.AssertStoredInAsync(sqlite);
        Assert.Equal(ActivityKind.Repair, (await sqlite.Tasks.GetAsync(data.Tasks[0].Id, Ct))!.Kind);

        await using JsonWorkTrackerStore back = NewJson("json-back");
        await back.InitializeAsync(Ct);
        await new StorageTransferService().CopyAllAsync(sqlite, back, Ct);
        await data.AssertStoredInAsync(back);
        Assert.Equal(ActivityKind.Repair, (await back.Tasks.GetAsync(data.Tasks[0].Id, Ct))!.Kind);
    }

    [Fact]
    public async Task ACopy_IsOneWrite()
    {
        InMemoryWorkTrackerStore source = new();
        await Sample().InsertIntoAsync(source);
        CountingStore target = new(new InMemoryWorkTrackerStore());

        await new StorageTransferService().CopyAllAsync(source, target, Ct);

        Assert.Equal(1, target.InsertedTogether);
        Assert.Equal([0, 0, 0, 0], target.Writes);
    }

    [Fact]
    public async Task ACopyThatFails_LeavesTheTargetEmpty_AndCanBeTriedAgain()
    {
        Data data = Sample();
        InMemoryWorkTrackerStore source = new();
        await data.InsertIntoAsync(source);
        await using JsonWorkTrackerStore target = NewJson("target");
        await target.InitializeAsync(Ct);

        // A directory squatting on the last file makes its replacement fail, after the three others.
        string squatter = Path.Combine(_directory, "target", "follow-ups.json");
        Directory.CreateDirectory(squatter);
        await Assert.ThrowsAsync<StorageException>(() => new StorageTransferService().CopyAllAsync(source, target, Ct));

        Assert.Empty(await target.Projects.GetAllAsync(Ct));
        Directory.Delete(squatter);
        await using JsonWorkTrackerStore reopened = NewJson("target");
        await reopened.InitializeAsync(Ct);
        await new StorageTransferService().CopyAllAsync(source, reopened, Ct);
        await data.AssertStoredInAsync(reopened);
        Assert.Empty(Directory.GetFiles(Path.Combine(_directory, "target"), "*.tmp"));
    }

    [Theory]
    [InlineData("projects")]
    [InlineData("topics")]
    [InlineData("tasks")]
    [InlineData("follow-ups")]
    public async Task NonEmptyTarget_IsRefused(string filled)
    {
        Data data = Sample();
        await using JsonWorkTrackerStore source = NewJson("json");
        await source.InitializeAsync(Ct);
        await data.InsertIntoAsync(source);
        await using SqlWorkTrackerStore target = NewSqlite();
        await target.InitializeAsync(Ct);
        switch (filled)
        {
            case "projects":
                await target.Projects.InsertAsync(data.Project with { Id = Guid.NewGuid() }, Ct);
                break;
            case "topics":
                await target.Topics.InsertAsync(data.Topics[0] with { Id = Guid.NewGuid() }, Ct);
                break;
            case "tasks":
                await target.Tasks.InsertAsync(data.Tasks[0] with { Id = Guid.NewGuid() }, Ct);
                break;
            default:
                await target.FollowUps.InsertAsync(data.FollowUps[0] with { Id = Guid.NewGuid() }, Ct);
                break;
        }

        await Assert.ThrowsAsync<StorageException>(() => new StorageTransferService().CopyAllAsync(source, target, Ct));

        int total = (await target.Projects.GetAllAsync(Ct)).Count + (await target.Topics.GetAllAsync(Ct)).Count
            + (await target.Tasks.GetAllAsync(Ct)).Count + (await target.FollowUps.GetAllAsync(Ct)).Count;
        Assert.Equal(1, total);
    }

    private static Data Sample()
    {
        Project project = new() { Id = Guid.NewGuid(), Name = "ERP", Description = "# Goals", SortOrder = 2, CreatedAt = Created, UpdatedAt = Created };
        Topic migration = new() { Id = Guid.NewGuid(), ProjectId = project.Id, Name = "Migration", CreatedAt = Created, UpdatedAt = Created };
        Topic training = new() { Id = Guid.NewGuid(), ProjectId = project.Id, Name = "Training", SortOrder = 1, IsArchived = true, CreatedAt = Created.AddSeconds(1), UpdatedAt = Created };
        TaskItem tagged = new()
        {
            Id = Guid.NewGuid(),
            TopicId = migration.Id,
            Title = "Do it",
            Status = TaskItemStatus.Done,
            Kind = ActivityKind.Repair,
            Tags = ["erp", "client", "été"],
            DueDate = new DateOnly(2026, 12, 31),
            CreatedAt = Created,
            UpdatedAt = Created,
            CompletedAt = Created,
        };
        TaskItem untagged = new() { Id = Guid.NewGuid(), TopicId = training.Id, Title = "Plan", CreatedAt = Created.AddSeconds(1), UpdatedAt = Created };
        FollowUp exact = new() { Id = Guid.NewGuid(), TopicId = migration.Id, OccurredAt = new DateTime(2026, 12, 12, 14, 37, 0), Precision = FollowUpDatePrecision.Exact, Title = "Call", Description = "# Notes", CreatedAt = Created, UpdatedAt = Created };
        FollowUp day = new() { Id = Guid.NewGuid(), TopicId = migration.Id, OccurredAt = new DateTime(2026, 12, 10), Precision = FollowUpDatePrecision.Day, Title = "Mail", CreatedAt = Created.AddSeconds(1), UpdatedAt = Created };
        FollowUp approximate = new() { Id = Guid.NewGuid(), TopicId = training.Id, OccurredAt = new DateTime(2026, 11, 1), Precision = FollowUpDatePrecision.Approximate, Title = "Talk", CreatedAt = Created.AddSeconds(2), UpdatedAt = Created };
        return new Data(project, [migration, training], [tagged, untagged], [exact, day, approximate]);
    }

    private JsonWorkTrackerStore NewJson(string folder) => new(Path.Combine(_directory, folder), NullLogger<JsonWorkTrackerStore>.Instance);

    private SqlWorkTrackerStore NewSqlite()
    {
        Directory.CreateDirectory(_directory);
        return new SqlWorkTrackerStore(
            new SqliteDialect(),
            SqliteWorkTrackerStoreTests.ConnectionString(Path.Combine(_directory, "target.db")),
            NullLogger<SqlWorkTrackerStore>.Instance);
    }

    private sealed record Data(Project Project, Topic[] Topics, TaskItem[] Tasks, FollowUp[] FollowUps)
    {
        public async Task InsertIntoAsync(IWorkTrackerStore store)
        {
            await store.Projects.InsertAsync(Project, Ct);
            foreach (Topic topic in Topics)
            {
                await store.Topics.InsertAsync(topic, Ct);
            }

            foreach (TaskItem task in Tasks)
            {
                await store.Tasks.InsertAsync(task, Ct);
            }

            foreach (FollowUp followUp in FollowUps)
            {
                await store.FollowUps.InsertAsync(followUp, Ct);
            }
        }

        public async Task AssertStoredInAsync(IWorkTrackerStore store)
        {
            Assert.Equal([Project], await store.Projects.GetAllAsync(Ct));
            Assert.Equal(Topics, await store.Topics.GetAllAsync(Ct));
            Assert.Equal(FollowUps, await store.FollowUps.GetAllAsync(Ct));

            TaskItem[] tasks = [.. await store.Tasks.GetAllAsync(Ct)];
            Assert.Equal(Tasks.Select(t => t.Id), tasks.Select(t => t.Id));
            for (int i = 0; i < Tasks.Length; i++)
            {
                Assert.Equal(Tasks[i].Tags, tasks[i].Tags);
                Assert.Equal(Tasks[i], tasks[i] with { Tags = Tasks[i].Tags });
            }
        }
    }
}
