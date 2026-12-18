using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Exchange;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.Storage.Json;
using Enigma.WorkTracker.Core.Storage.Sql;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Enigma.WorkTracker.Core.UnitTests.Storage.Sql;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Exchange;

public sealed class WorkspaceExchangeRoundTripTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "worktracker-roundtrip-" + Guid.NewGuid().ToString("N"));
    private readonly DataWriteLock _writeLock = new();

    public WorkspaceExchangeRoundTripTests()
    {
        Directory.CreateDirectory(_directory);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _writeLock.Dispose();
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public async Task JsonStore_ToFile_ToSqlite_ToFile_ToJsonStore_PreservesEveryRecord()
    {
        WorkspaceData sample = SampleWorkspace.Create();
        await using JsonWorkTrackerStore json = new(Path.Combine(_directory, "json"), NullLogger<JsonWorkTrackerStore>.Instance);
        await json.InitializeAsync(Ct);
        await InsertAsync(json, sample);
        await using SqlWorkTrackerStore sqlite = new(
            new SqliteDialect(),
            SqliteWorkTrackerStoreTests.ConnectionString(Path.Combine(_directory, "target.db")),
            NullLogger<SqlWorkTrackerStore>.Instance);
        await sqlite.InitializeAsync(Ct);
        await using JsonWorkTrackerStore back = new(Path.Combine(_directory, "json-back"), NullLogger<JsonWorkTrackerStore>.Instance);
        await back.InitializeAsync(Ct);

        await TransferAsync(json, sqlite, Path.Combine(_directory, "from-json.json"));
        SampleWorkspace.AssertEqual(sample, await WorkspaceImportTests.StoredAsync(sqlite));
        Assert.Equal(ActivityKind.Documentation, (await sqlite.Tasks.GetAsync(sample.Tasks[0].Id, Ct))!.Kind);

        await TransferAsync(sqlite, back, Path.Combine(_directory, "from-sqlite.json"));
        SampleWorkspace.AssertEqual(sample, await WorkspaceImportTests.StoredAsync(back));
    }

    private static async Task InsertAsync(IWorkTrackerStore store, WorkspaceData data)
    {
        foreach (Project project in data.Projects)
        {
            await store.Projects.InsertAsync(project, Ct);
        }

        foreach (Topic topic in data.Topics)
        {
            await store.Topics.InsertAsync(topic, Ct);
        }

        foreach (TaskItem task in data.Tasks)
        {
            await store.Tasks.InsertAsync(task, Ct);
        }

        foreach (FollowUp followUp in data.FollowUps)
        {
            await store.FollowUps.InsertAsync(followUp, Ct);
        }
    }

    private async Task TransferAsync(IWorkTrackerStore source, IWorkTrackerStore target, string filePath)
    {
        WorkspaceExchangeService from = new(source, _writeLock, new RecordingNotifier(), NullLogger<WorkspaceExchangeService>.Instance);
        WorkspaceExchangeService to = new(target, _writeLock, new RecordingNotifier(), NullLogger<WorkspaceExchangeService>.Instance);

        await from.ExportAsync(filePath, await from.ReadWorkspaceAsync(Ct), Ct);
        ImportFile file = await to.ReadFileAsync(filePath, Ct);
        Assert.Empty(file.ExistingIds);
        ImportResult result = await to.ImportAsync(file.Data, Ct);

        Assert.Equal(new ExchangeCounts(2, 3, 3, 3), result.Created);
    }
}
