using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.Storage.Sql;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Storage.Sql;

public sealed class SqliteWorkTrackerStoreTests : WorkTrackerStoreContractTests, IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "worktracker-sqlite-" + Guid.NewGuid().ToString("N"));

    public SqliteWorkTrackerStoreTests()
    {
        Directory.CreateDirectory(_directory);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    /// <summary>A connection string without pooling, so the file can be deleted when the test ends.</summary>
    internal static string ConnectionString(string filePath) => new SqliteConnectionStringBuilder
    {
        DataSource = filePath,
        Mode = SqliteOpenMode.ReadWriteCreate,
        Pooling = false,
    }.ToString();

    protected override Task<IWorkTrackerStore> CreateStoreAsync() => Task.FromResult<IWorkTrackerStore>(NewStore());

    protected override Task<IWorkTrackerStore> ReopenStoreAsync() => Task.FromResult<IWorkTrackerStore>(NewStore());

    [Fact]
    public async Task ADatabaseFileInAMissingFolder_IsCreated()
    {
        string file = Path.Combine(_directory, "nested", "deeper", "worktracker.db");
        await using SqlWorkTrackerStore store = new(new SqliteDialect(), ConnectionString(file), NullLogger<SqlWorkTrackerStore>.Instance);

        await store.InitializeAsync(Ct);

        Assert.True(File.Exists(file));
    }

    [Fact]
    public async Task ACommandStoppedByItsCaller_IsACancellation_EvenWhenTheProviderReportsAFailure()
    {
        await using SqlWorkTrackerStore store = new(new SqliteDialect(), ConnectionString(Path.Combine(_directory, "worktracker.db")), NullLogger<SqlWorkTrackerStore>.Instance);
        SqliteException interrupted = new("interrupted", 9);
        using CancellationTokenSource stop = new();

        await Assert.ThrowsAsync<StorageException>(() => store.RunAsync<int>(_ => throw interrupted, stop.Token));
        OperationCanceledException cancelled = await Assert.ThrowsAsync<OperationCanceledException>(() => store.RunAsync<int>(
            _ =>
            {
                stop.Cancel();
                throw interrupted;
            },
            stop.Token));

        Assert.Same(interrupted, cancelled.InnerException);
    }

    [Fact]
    public async Task AMalformedConnectionString_FailsWithStorageException()
    {
        await using SqlWorkTrackerStore store = new(new SqliteDialect(), "Data Source=x;Nonsense=1", NullLogger<SqlWorkTrackerStore>.Instance);

        StorageException error = await Assert.ThrowsAsync<StorageException>(() => store.InitializeAsync(Ct));

        Assert.Contains("SQLite", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UnreadableStoredValue_FailsWithStorageException()
    {
        await using IWorkTrackerStore store = NewStore();
        await store.InitializeAsync(Ct);
        TaskItem task = MinimalTask();
        await store.Tasks.InsertAsync(task, Ct);
        await using (SqliteConnection connection = new(ConnectionString(DatabaseFile)))
        {
            await connection.OpenAsync(Ct);
            await using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "UPDATE tasks SET tags = 'not json'";
            await command.ExecuteNonQueryAsync(Ct);
        }

        await Assert.ThrowsAsync<StorageException>(() => store.Tasks.GetAsync(task.Id, Ct));
    }

    private string DatabaseFile => Path.Combine(_directory, "worktracker.db");

    private SqlWorkTrackerStore NewStore()
        => new(new SqliteDialect(), ConnectionString(DatabaseFile), NullLogger<SqlWorkTrackerStore>.Instance);
}
