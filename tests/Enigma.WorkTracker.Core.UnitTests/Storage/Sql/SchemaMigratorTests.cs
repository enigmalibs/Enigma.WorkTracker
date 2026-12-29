using System;
using System.Data.Common;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.Storage.Sql;
using Enigma.WorkTracker.Core.UnitTests.Fakes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Storage.Sql;

public sealed class SchemaMigratorTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "worktracker-migrator-" + Guid.NewGuid().ToString("N"));
    private readonly SqliteDialect _dialect = new();
    private readonly string _connectionString;

    public SchemaMigratorTests()
    {
        Directory.CreateDirectory(_directory);
        _connectionString = SqliteWorkTrackerStoreTests.ConnectionString(Path.Combine(_directory, "worktracker.db"));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public async Task FreshDatabase_ReachesTheLatestVersion()
    {
        await using DbConnection connection = await OpenAsync();
        SchemaMigrator migrator = new(_dialect, NullLogger.Instance);

        int version = await migrator.MigrateAsync(connection, Ct);

        Assert.Equal(migrator.LatestVersion, version);
        Assert.Equal(2, version);
        Assert.Equal(2, await SchemaMigrator.ReadVersionAsync(connection, Ct));
        foreach (string table in new[] { "projects", "topics", "tasks", "follow_ups" })
        {
            Assert.Equal(0L, await connection.ExecuteScalarAsync<long>(new CommandDefinition("SELECT COUNT(*) FROM " + table, cancellationToken: Ct)));
        }
    }

    [Fact]
    public async Task SecondRun_ChangesNothing()
    {
        await using DbConnection connection = await OpenAsync();
        SchemaMigrator migrator = new(_dialect, NullLogger.Instance);
        await migrator.MigrateAsync(connection, Ct);
        string schemaBefore = await SchemaTextAsync(connection);

        int version = await migrator.MigrateAsync(connection, Ct);

        Assert.Equal(2, version);
        Assert.Equal(2L, await connection.ExecuteScalarAsync<long>(new CommandDefinition("SELECT COUNT(*) FROM schema_version", cancellationToken: Ct)));
        Assert.Equal(schemaBefore, await SchemaTextAsync(connection));
    }

    [Fact]
    public async Task AMigrationInterruptedBeforeItsVersionWasRecorded_RunsAgain()
    {
        // MySQL commits each CREATE TABLE on its own: the tables can exist while the version is still 0.
        await using DbConnection connection = await OpenAsync();
        foreach (TableDefinition table in SqlSchema.Tables)
        {
            await connection.ExecuteAsync(new CommandDefinition(_dialect.CreateTableStatement(table), cancellationToken: Ct));
        }

        int version = await new SchemaMigrator(_dialect, NullLogger.Instance).MigrateAsync(connection, Ct);

        Assert.Equal(2, version);
    }

    [Fact]
    public async Task ADatabaseAtVersion1_GainsTheKindColumns()
    {
        await using DbConnection connection = await OpenAsync();
        await CreateVersion1Async(connection);
        await ExecuteAsync(connection,
            "INSERT INTO tasks (id, topic_id, title, description, status, priority, requester, due_date, tags, created_at, updated_at, completed_at) " +
            "VALUES ('6f1c2d3e-0000-0000-0000-000000000001', '6f1c2d3e-0000-0000-0000-000000000002', 'Old task', NULL, 'Todo', 'Normal', " +
            "NULL, NULL, '[]', '2026-01-01T00:00:00.000Z', '2026-01-01T00:00:00.000Z', NULL)");

        int version = await new SchemaMigrator(_dialect, NullLogger.Instance).MigrateAsync(connection, Ct);

        Assert.Equal(2, version);
        Assert.Equal(1L, await KindColumnCountAsync(connection, "tasks"));
        Assert.Equal(1L, await KindColumnCountAsync(connection, "follow_ups"));
        Assert.Equal(1L, await connection.ExecuteScalarAsync<long>(new CommandDefinition("SELECT COUNT(*) FROM tasks WHERE title = 'Old task' AND kind IS NULL", cancellationToken: Ct)));
    }

    [Fact]
    public async Task AKindColumnAddedBeforeAnInterruption_IsNotAddedTwice()
    {
        await using DbConnection connection = await OpenAsync();
        await CreateVersion1Async(connection);
        await ExecuteAsync(connection, "ALTER TABLE tasks ADD COLUMN kind TEXT NULL");
        RecordingLogger<SchemaMigrator> log = new();

        int version = await new SchemaMigrator(_dialect, log).MigrateAsync(connection, Ct);

        // Only the probe that failed is logged, with the reason: it may be another than a missing column.
        (LogLevel level, string message, Exception? exception) = Assert.Single(log.Entries);
        Assert.Equal(LogLevel.Debug, level);
        Assert.Contains("follow_ups.kind", message, StringComparison.Ordinal);
        Assert.IsType<DbException>(exception, exactMatch: false);
        Assert.Equal(2, version);
        Assert.Equal(1L, await KindColumnCountAsync(connection, "tasks"));
        Assert.Equal(1L, await KindColumnCountAsync(connection, "follow_ups"));
    }

    [Fact]
    public async Task NewerDatabase_Throws()
    {
        await using DbConnection connection = await OpenAsync();
        await new SchemaMigrator(_dialect, NullLogger.Instance).MigrateAsync(connection, Ct);
        await connection.ExecuteAsync(new CommandDefinition("INSERT INTO schema_version (version) VALUES (99)", cancellationToken: Ct));

        StorageException error = await Assert.ThrowsAsync<StorageException>(() => new SchemaMigrator(_dialect, NullLogger.Instance).MigrateAsync(connection, Ct));

        Assert.Contains("newer version of Enigma Work Tracker", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FailingMigration_IsRolledBack()
    {
        await using DbConnection connection = await OpenAsync();
        SchemaMigrator broken = new(_dialect, [new SchemaMigration(1, _ => ["CREATE TABLE probe (id TEXT NOT NULL)", "THIS IS NOT SQL"])], NullLogger.Instance);

        await Assert.ThrowsAnyAsync<DbException>(() => broken.MigrateAsync(connection, Ct));

        Assert.Equal(0, await SchemaMigrator.ReadVersionAsync(connection, Ct));
        Assert.Equal(0L, await connection.ExecuteScalarAsync<long>(new CommandDefinition("SELECT COUNT(*) FROM sqlite_master WHERE name = 'probe'", cancellationToken: Ct)));
    }

    // The tables of version 1, written out: SqlSchema.Tables describes the current schema.
    private static async Task CreateVersion1Async(DbConnection connection)
    {
        await ExecuteAsync(connection,
            "CREATE TABLE tasks (id TEXT NOT NULL PRIMARY KEY, topic_id TEXT NOT NULL, title TEXT NOT NULL, description TEXT NULL, " +
            "status TEXT NOT NULL, priority TEXT NOT NULL, requester TEXT NULL, due_date TEXT NULL, tags TEXT NOT NULL, " +
            "created_at TEXT NOT NULL, updated_at TEXT NOT NULL, completed_at TEXT NULL)");
        await ExecuteAsync(connection,
            "CREATE TABLE follow_ups (id TEXT NOT NULL PRIMARY KEY, topic_id TEXT NOT NULL, occurred_at TEXT NOT NULL, " +
            "date_precision TEXT NOT NULL, title TEXT NOT NULL, description TEXT NULL, created_at TEXT NOT NULL, updated_at TEXT NOT NULL)");
        await ExecuteAsync(connection, "CREATE TABLE schema_version (version INTEGER NOT NULL)");
        await ExecuteAsync(connection, "INSERT INTO schema_version (version) VALUES (1)");
    }

    private static Task<long> KindColumnCountAsync(DbConnection connection, string table)
        => connection.ExecuteScalarAsync<long>(new CommandDefinition($"SELECT COUNT(*) FROM pragma_table_info('{table}') WHERE name = 'kind'", cancellationToken: Ct));

    private static Task<int> ExecuteAsync(DbConnection connection, string sql)
        => connection.ExecuteAsync(new CommandDefinition(sql, cancellationToken: Ct));

    private async Task<DbConnection> OpenAsync()
    {
        DbConnection connection = _dialect.CreateConnection(_connectionString);
        await connection.OpenAsync(Ct);
        return connection;
    }

    private static async Task<string> SchemaTextAsync(DbConnection connection)
        => string.Join("\n", await connection.QueryAsync<string>(new CommandDefinition("SELECT sql FROM sqlite_master ORDER BY name", cancellationToken: Ct)));
}
