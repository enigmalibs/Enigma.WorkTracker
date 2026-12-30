using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.Storage.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Storage.Json;

public sealed class JsonWorkTrackerStoreTests : WorkTrackerStoreContractTests, IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "worktracker-json-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    protected override Task<IWorkTrackerStore> CreateStoreAsync() => Task.FromResult<IWorkTrackerStore>(NewStore());

    protected override Task<IWorkTrackerStore> ReopenStoreAsync() => Task.FromResult<IWorkTrackerStore>(NewStore());

    [Fact]
    public async Task CorruptFile_ThrowsStorageException_AndIsLeftUnchanged()
    {
        Directory.CreateDirectory(_directory);
        string file = Path.Combine(_directory, "tasks.json");
        const string corrupt = "{ \"schemaVersion\": 1, \"items\": [ { \"id\": ";
        await File.WriteAllTextAsync(file, corrupt, Ct);
        JsonWorkTrackerStore store = NewStore();

        StorageException error = await Assert.ThrowsAsync<StorageException>(() => store.InitializeAsync(Ct));

        Assert.Contains(file, error.Message, StringComparison.Ordinal);
        Assert.Equal(corrupt, await File.ReadAllTextAsync(file, Ct));
    }

    [Theory]
    [InlineData("projects.json")]
    [InlineData("topics.json")]
    [InlineData("tasks.json")]
    [InlineData("follow-ups.json")]
    public async Task NewerSchemaVersion_ThrowsStorageException(string fileName)
    {
        Directory.CreateDirectory(_directory);
        string file = Path.Combine(_directory, fileName);
        await File.WriteAllTextAsync(file, """{ "schemaVersion": 2, "items": [] }""", Ct);

        StorageException error = await Assert.ThrowsAsync<StorageException>(() => NewStore().InitializeAsync(Ct));

        Assert.Contains(file, error.Message, StringComparison.Ordinal);
        Assert.Contains("newer version of Enigma Work Tracker", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CallsBeforeInitialize_ThrowInvalidOperation()
    {
        JsonWorkTrackerStore store = NewStore();

        await Assert.ThrowsAsync<InvalidOperationException>(() => store.Tasks.GetAllAsync(Ct));
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.Projects.InsertAsync(MinimalProject(), Ct));
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.Topics.DeleteByProjectAsync(Guid.NewGuid(), Ct));
    }

    [Fact]
    public async Task Writes_LeaveNoTemporaryFile()
    {
        JsonWorkTrackerStore store = NewStore();
        await store.InitializeAsync(Ct);
        TaskItem task = MinimalTask();

        await store.Tasks.InsertAsync(task, Ct);
        await store.Tasks.UpdateAsync(task with { Title = "Changed" }, Ct);
        await store.Tasks.DeleteAsync(task.Id, Ct);
        await store.FollowUps.InsertAsync(MinimalFollowUp(), Ct);
        await store.FollowUps.DeleteByTopicAsync(Guid.NewGuid(), Ct);

        Assert.Empty(Directory.GetFiles(_directory, "*.tmp"));
    }

    [Fact]
    public async Task WrittenFiles_AreIndentedJson_WithSchemaVersion1_StringEnums_TagArrays_AndZonelessOccurredAt()
    {
        JsonWorkTrackerStore store = NewStore();
        await store.InitializeAsync(Ct);
        await store.Projects.InsertAsync(FullProject(), Ct);
        await store.Topics.InsertAsync(FullTopic(), Ct);
        await store.Tasks.InsertAsync(FullTask(), Ct);
        await store.FollowUps.InsertAsync(FullFollowUp(), Ct);

        Assert.Equal(
            ["follow-ups.json", "projects.json", "tasks.json", "topics.json"],
            Directory.GetFiles(_directory).Select(Path.GetFileName).Order(StringComparer.Ordinal));

        string tasksJson = await File.ReadAllTextAsync(Path.Combine(_directory, "tasks.json"), Ct);
        using JsonDocument tasks = JsonDocument.Parse(tasksJson);
        Assert.Equal(1, tasks.RootElement.GetProperty("schemaVersion").GetInt32());
        JsonElement task = tasks.RootElement.GetProperty("items")[0];
        Assert.Equal("ToTest", task.GetProperty("status").GetString());
        Assert.Equal("Urgent", task.GetProperty("priority").GetString());
        Assert.Equal("2026-12-31", task.GetProperty("dueDate").GetString());
        Assert.Equal(JsonValueKind.Array, task.GetProperty("tags").ValueKind);
        Assert.Equal(["erp", "client", "budget", "q1-2027", "été"], task.GetProperty("tags").EnumerateArray().Select(tag => tag.GetString()));
        Assert.Contains("\n  \"items\": [", tasksJson.ReplaceLineEndings("\n"), StringComparison.Ordinal);

        using JsonDocument followUps = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(_directory, "follow-ups.json"), Ct));
        Assert.Equal(1, followUps.RootElement.GetProperty("schemaVersion").GetInt32());
        JsonElement followUp = followUps.RootElement.GetProperty("items")[0];
        Assert.Equal("2026-12-12T14:37:00", followUp.GetProperty("occurredAt").GetString());
        Assert.Equal("Exact", followUp.GetProperty("precision").GetString());

        foreach (string file in new[] { "projects.json", "topics.json" })
        {
            using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(_directory, file), Ct));
            Assert.Equal(1, document.RootElement.GetProperty("schemaVersion").GetInt32());
            Assert.Equal(1, document.RootElement.GetProperty("items").GetArrayLength());
        }
    }

    [Fact]
    public async Task FailedWrite_RollsBackTheChange_AndThrowsStorageException()
    {
        JsonWorkTrackerStore store = NewStore();
        await store.InitializeAsync(Ct);
        Project kept = MinimalProject() with { Name = "Kept" };
        await store.Projects.InsertAsync(kept, Ct);

        // A directory squatting on the temporary file name makes the next write fail.
        Directory.CreateDirectory(Path.Combine(_directory, "projects.json.tmp"));

        await Assert.ThrowsAsync<StorageException>(() => store.Projects.InsertAsync(MinimalProject() with { Name = "Lost" }, Ct));
        await Assert.ThrowsAsync<StorageException>(() => store.Projects.UpdateAsync(kept with { Name = "Renamed" }, Ct));
        await Assert.ThrowsAsync<StorageException>(() => store.Projects.DeleteAsync(kept.Id, Ct));
        await Assert.ThrowsAsync<StorageException>(() => store.Projects.SaveManyAsync([kept with { Name = "Renamed" }, MinimalProject()], Ct));
        await Assert.ThrowsAsync<StorageException>(() => store.Projects.DeleteManyAsync([kept.Id], Ct));

        Assert.Equal([kept], await store.Projects.GetAllAsync(Ct));
    }

    [Fact]
    public async Task FailedDeleteWhereWrite_LeavesTheCollectionUnchanged_InOrder()
    {
        JsonWorkTrackerStore store = NewStore();
        await store.InitializeAsync(Ct);
        Guid topicId = Guid.NewGuid();
        TaskItem[] tasks =
        [
            MinimalTask() with { TopicId = topicId, Title = "first, removed" },
            MinimalTask() with { Title = "second, kept" },
            MinimalTask() with { TopicId = topicId, Title = "third, removed" },
            MinimalTask() with { Title = "fourth, kept" },
            MinimalTask() with { TopicId = topicId, Title = "fifth, removed" },
        ];
        foreach (TaskItem task in tasks)
        {
            await store.Tasks.InsertAsync(task, Ct);
        }

        Directory.CreateDirectory(Path.Combine(_directory, "tasks.json.tmp"));

        await Assert.ThrowsAsync<StorageException>(() => store.Tasks.DeleteByTopicAsync(topicId, Ct));

        Assert.Equal(tasks.Select(t => t.Id), (await store.Tasks.GetAllAsync(Ct)).Select(t => t.Id));
    }

    [Fact]
    public async Task DeleteWhere_WithNoMatch_WritesNothing()
    {
        JsonWorkTrackerStore store = NewStore();
        await store.InitializeAsync(Ct);
        await store.FollowUps.InsertAsync(MinimalFollowUp(), Ct);

        // Any write would now fail, so a 0 result proves nothing was written.
        Directory.CreateDirectory(Path.Combine(_directory, "follow-ups.json.tmp"));

        Assert.Equal(0, await store.FollowUps.DeleteByTopicAsync(Guid.NewGuid(), Ct));
    }

    [Fact]
    public async Task MissingFiles_GiveAnEmptyStore()
    {
        JsonWorkTrackerStore store = NewStore();

        await store.InitializeAsync(Ct);

        Assert.Empty(await store.Projects.GetAllAsync(Ct));
        Assert.Empty(await store.Topics.GetAllAsync(Ct));
        Assert.Empty(await store.Tasks.GetAllAsync(Ct));
        Assert.Empty(await store.FollowUps.GetAllAsync(Ct));
        Assert.True(Directory.Exists(_directory));
    }

    [Fact]
    public async Task FilesWithoutAKind_LoadAsGeneral()
    {
        JsonWorkTrackerStore writer = NewStore();
        await writer.InitializeAsync(Ct);
        TaskItem task = MinimalTask() with { Kind = ActivityKind.Bug };
        FollowUp followUp = MinimalFollowUp() with { Kind = ActivityKind.Decision };
        await writer.Tasks.InsertAsync(task, Ct);
        await writer.FollowUps.InsertAsync(followUp, Ct);
        await RemoveKindAsync("tasks.json");
        await RemoveKindAsync("follow-ups.json");

        JsonWorkTrackerStore reader = NewStore();
        await reader.InitializeAsync(Ct);

        Assert.Equal(ActivityKind.General, (await reader.Tasks.GetAsync(task.Id, Ct))!.Kind);
        Assert.Equal(ActivityKind.General, (await reader.FollowUps.GetAsync(followUp.Id, Ct))!.Kind);
    }

    // A file written before the kind existed: the shape the store writes, without the property.
    private async Task RemoveKindAsync(string fileName)
    {
        string file = Path.Combine(_directory, fileName);
        JsonNode root = JsonNode.Parse(await File.ReadAllTextAsync(file, Ct))!;
        foreach (JsonNode? item in root["items"]!.AsArray())
        {
            Assert.True(item!.AsObject().Remove("kind"));
        }

        await File.WriteAllTextAsync(file, root.ToJsonString(), Ct);
    }

    private JsonWorkTrackerStore NewStore() => new(_directory, NullLogger<JsonWorkTrackerStore>.Instance);
}
