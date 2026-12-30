using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Exchange;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Exchange;

public sealed class WorkspaceExchangeServiceTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "worktracker-exchange-" + Guid.NewGuid().ToString("N"));
    private readonly InMemoryWorkTrackerStore _store = new();
    private readonly DataWriteLock _writeLock = new();
    private readonly WorkspaceExchangeService _service;

    public WorkspaceExchangeServiceTests()
    {
        Directory.CreateDirectory(_directory);
        _service = new WorkspaceExchangeService(_store, _writeLock, new RecordingNotifier(), NullLogger<WorkspaceExchangeService>.Instance);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private string FilePath => Path.Combine(_directory, "export.json");

    public void Dispose()
    {
        _writeLock.Dispose();
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public async Task Export_ThenReadFile_GivesBackEveryRecord()
    {
        WorkspaceData sample = SampleWorkspace.Create();

        await _service.ExportAsync(FilePath, sample, Ct);
        ImportFile file = await _service.ReadFileAsync(FilePath, Ct);

        SampleWorkspace.AssertEqual(sample, file.Data);
        Assert.Empty(file.ExistingIds);
    }

    [Fact]
    public async Task Export_WritesTheEnvelope_EnumsByName_AndReadableAccents()
    {
        await _service.ExportAsync(FilePath, SampleWorkspace.Create(), Ct);
        string text = await File.ReadAllTextAsync(FilePath, Ct);

        Assert.Contains("\"format\": \"enigma-work-tracker\"", text, StringComparison.Ordinal);
        Assert.Contains("\"formatVersion\": 1", text, StringComparison.Ordinal);
        Assert.Contains("\"appVersion\": \"", text, StringComparison.Ordinal);
        Assert.Contains("\"status\": \"Done\"", text, StringComparison.Ordinal);
        Assert.Contains("\"precision\": \"Approximate\"", text, StringComparison.Ordinal);
        Assert.Contains("été", text, StringComparison.Ordinal);
        Assert.False(File.Exists(FilePath + ".tmp"));
    }

    [Fact]
    public async Task Export_TheSameSelectionTwice_GivesIdenticalFiles_WhateverTheOrderGiven()
    {
        WorkspaceData sample = SampleWorkspace.Create();
        WorkspaceData reversed = new([.. sample.Projects.Reverse()], [.. sample.Topics.Reverse()], [.. sample.Tasks.Reverse()], [.. sample.FollowUps.Reverse()]);
        string second = Path.Combine(_directory, "second.json");

        await _service.ExportAsync(FilePath, sample, Ct);
        await _service.ExportAsync(second, reversed, Ct);

        Assert.Equal(await File.ReadAllBytesAsync(FilePath, Ct), await File.ReadAllBytesAsync(second, Ct));
    }

    [Fact]
    public async Task Export_ReplacesAnExistingFile()
    {
        await File.WriteAllTextAsync(FilePath, "old content", Ct);

        WorkspaceData sample = SampleWorkspace.Create();

        await _service.ExportAsync(FilePath, sample, Ct);

        SampleWorkspace.AssertEqual(sample, (await _service.ReadFileAsync(FilePath, Ct)).Data);
    }

    [Fact]
    public async Task Export_ASubset_IsWrittenAsGiven()
    {
        WorkspaceData sample = SampleWorkspace.Create();
        WorkspaceData subset = new([sample.Projects[1]], [sample.Topics[2]], [sample.Tasks[2]], []);

        await _service.ExportAsync(FilePath, subset, Ct);

        SampleWorkspace.AssertEqual(subset, (await _service.ReadFileAsync(FilePath, Ct)).Data);
    }

    [Fact]
    public async Task Export_AnUnclosedSelection_IsRefused_AndWritesNothing()
    {
        WorkspaceData sample = SampleWorkspace.Create();
        WorkspaceData unclosed = new([], [sample.Topics[0]], [], []);

        DomainValidationException error = await Assert.ThrowsAsync<DomainValidationException>(() => _service.ExportAsync(FilePath, unclosed, Ct));

        Assert.Equal(["Topic \"Migration\": its project is missing."], error.Errors);
        Assert.Empty(Directory.GetFiles(_directory));
    }

    [Fact]
    public async Task Export_ToAMissingFolder_Throws_AndLeavesNoTemporaryFile()
    {
        string path = Path.Combine(_directory, "missing", "export.json");

        ExchangeFileException error = await Assert.ThrowsAsync<ExchangeFileException>(() => _service.ExportAsync(path, SampleWorkspace.Create(), Ct));

        Assert.StartsWith($"The file {path} could not be written: ", error.Message, StringComparison.Ordinal);
        Assert.False(File.Exists(path + ".tmp"));
        Assert.Empty(Directory.GetFileSystemEntries(_directory));
    }

    [Fact]
    public async Task Export_Cancelled_WritesNothing()
    {
        using CancellationTokenSource cancelled = new();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _service.ExportAsync(FilePath, SampleWorkspace.Create(), cancelled.Token));

        Assert.Empty(Directory.GetFiles(_directory));
    }

    [Fact]
    public async Task ReadFile_MissingFile_IsRefused()
    {
        ExchangeFileException error = await Assert.ThrowsAsync<ExchangeFileException>(() => _service.ReadFileAsync(FilePath, Ct));

        Assert.Equal($"The file {FilePath} does not exist.", error.Message);
    }

    [Theory]
    [InlineData("not json", "is not a valid export: ")]
    [InlineData("null document", "is not a valid export: it holds no document.")]
    [InlineData("empty object", "is not an Enigma Work Tracker export.")]
    [InlineData("another format", "is not an Enigma Work Tracker export.")]
    [InlineData("format version 2", "was created by a newer version of Enigma Work Tracker (format version 2).")]
    [InlineData("format version 0", "has no valid format version.")]
    [InlineData("item without id", "is not a valid export: ")]
    [InlineData("unknown status name", "is not a valid export: ")]
    [InlineData("numeric status 99", "is not valid: Task \"Write the report\": the status is not valid.")]
    [InlineData("topic without its project", "is not valid: Topic \"Archive\": its project is missing.")]
    [InlineData("same id twice", "is not valid: Task \"Plan the sessions\": its id is used twice.")]
    [InlineData("null item", "is not valid: The data holds an empty item.")]
    public async Task ReadFile_RefusesAnInvalidFile(string change, string expected)
    {
        await _service.ExportAsync(FilePath, SampleWorkspace.Create(), Ct);
        await File.WriteAllTextAsync(FilePath, Spoil(await File.ReadAllTextAsync(FilePath, Ct), change), Ct);

        ExchangeFileException error = await Assert.ThrowsAsync<ExchangeFileException>(() => _service.ReadFileAsync(FilePath, Ct));

        string message = $"The file {FilePath} {expected}";
        if (expected.EndsWith(": ", StringComparison.Ordinal))
        {
            Assert.StartsWith(message, error.Message, StringComparison.Ordinal);
        }
        else
        {
            Assert.Equal(message, error.Message);
        }
    }

    [Fact]
    public async Task ReadFile_ListsTheFirstFiveErrors_AndCountsTheRest()
    {
        await _service.ExportAsync(FilePath, SampleWorkspace.Create(), Ct);
        JsonNode document = JsonNode.Parse(await File.ReadAllTextAsync(FilePath, Ct))!;
        foreach (JsonNode? task in document["tasks"]!.AsArray())
        {
            task!["status"] = 99;
            task["priority"] = 99;
            task["kind"] = 99;
        }

        await File.WriteAllTextAsync(FilePath, document.ToJsonString(), Ct);

        ExchangeFileException error = await Assert.ThrowsAsync<ExchangeFileException>(() => _service.ReadFileAsync(FilePath, Ct));

        Assert.StartsWith($"The file {FilePath} is not valid: Task \"Write the report\": the status is not valid. ", error.Message, StringComparison.Ordinal);
        Assert.EndsWith(" (and 4 more)", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReadFile_MissingLists_ReadAsEmpty()
    {
        await File.WriteAllTextAsync(FilePath, "{ \"format\": \"enigma-work-tracker\", \"formatVersion\": 1 }", Ct);

        ImportFile file = await _service.ReadFileAsync(FilePath, Ct);

        Assert.Equal(0, file.Data.Count);
        Assert.Empty(file.ExistingIds);
    }

    [Fact]
    public async Task ReadFile_ExistingIds_AreTheStoredIds_OfTheSameKind()
    {
        WorkspaceData sample = SampleWorkspace.Create();
        await _store.Projects.InsertAsync(sample.Projects[0], Ct);
        await _store.Topics.InsertAsync(sample.Topics[0], Ct);
        await _store.Tasks.InsertAsync(sample.Tasks[0], Ct);
        await _store.FollowUps.InsertAsync(sample.FollowUps[0] with { Id = sample.Tasks[1].Id }, Ct);
        await _service.ExportAsync(FilePath, sample, Ct);

        ImportFile file = await _service.ReadFileAsync(FilePath, Ct);

        Assert.Equal(
            new[] { sample.Projects[0].Id, sample.Topics[0].Id, sample.Tasks[0].Id }.Order(),
            file.ExistingIds.Order());
    }

    [Fact]
    public async Task ReadWorkspace_ReturnsEverything_InCanonicalOrder_WithoutOrphans()
    {
        WorkspaceData sample = SampleWorkspace.Create();
        foreach (Project project in sample.Projects.Reverse())
        {
            await _store.Projects.InsertAsync(project, Ct);
        }

        foreach (Topic topic in sample.Topics.Reverse())
        {
            await _store.Topics.InsertAsync(topic, Ct);
        }

        foreach (TaskItem task in sample.Tasks.Reverse())
        {
            await _store.Tasks.InsertAsync(task, Ct);
        }

        foreach (FollowUp followUp in sample.FollowUps.Reverse())
        {
            await _store.FollowUps.InsertAsync(followUp, Ct);
        }

        Topic orphanTopic = Entities.Topic(Guid.NewGuid(), "Orphan");
        await _store.Topics.InsertAsync(orphanTopic, Ct);
        await _store.Tasks.InsertAsync(Entities.Task(orphanTopic.Id, "Under the orphan"), Ct);
        await _store.Tasks.InsertAsync(Entities.Task(Guid.NewGuid(), "Orphan task"), Ct);
        await _store.FollowUps.InsertAsync(Entities.FollowUp(Guid.NewGuid(), "Orphan follow-up"), Ct);

        WorkspaceData workspace = await _service.ReadWorkspaceAsync(Ct);

        SampleWorkspace.AssertEqual(sample, workspace);
    }

    [Fact]
    public async Task ReadWorkspace_WaitsForTheWriteLock()
    {
        // This store answers at once: without the lock, the call below would have read it before it returns.
        CountingStore store = new(_store);
        WorkspaceExchangeService service = new(store, _writeLock, new RecordingNotifier(), NullLogger<WorkspaceExchangeService>.Instance);
        await _writeLock.WaitAsync(Ct);
        Task<WorkspaceData> reading = service.ReadWorkspaceAsync(Ct);
        Assert.Equal(0, store.Calls);

        _writeLock.Release();

        Assert.Equal(0, (await reading).Count);
        Assert.Equal([1, 1, 1, 1], store.FullReads);
    }

    private static string Spoil(string text, string change)
    {
        switch (change)
        {
            case "not json":
                return "this is not JSON";
            case "null document":
                return "null";
            case "empty object":
                return "{}";
        }

        JsonNode document = JsonNode.Parse(text)!;
        JsonArray tasks = document["tasks"]!.AsArray();
        switch (change)
        {
            case "another format":
                document["format"] = "something-else";
                break;
            case "format version 2":
                document["formatVersion"] = 2;
                break;
            case "format version 0":
                document["formatVersion"] = 0;
                break;
            case "item without id":
                tasks[0]!.AsObject().Remove("id");
                break;
            case "unknown status name":
                tasks[0]!["status"] = "Sleeping";
                break;
            case "numeric status 99":
                tasks[0]!["status"] = 99;
                break;
            case "topic without its project":
                document["projects"]!.AsArray().RemoveAt(1);
                break;
            case "same id twice":
                tasks[1]!["id"] = tasks[0]!["id"]!.GetValue<string>();
                break;
            case "null item":
                tasks.Add(null);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(change), change, "Unknown change.");
        }

        return document.ToJsonString();
    }
}
