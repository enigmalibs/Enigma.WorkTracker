using System;
using System.Data.Common;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.Storage.Sql;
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
        SchemaMigrator migrator = new(_dialect);

        int version = await migrator.MigrateAsync(connection, Ct);

        Assert.Equal(migrator.LatestVersion, version);
        Assert.Equal(1, version);
        Assert.Equal(1, await SchemaMigrator.ReadVersionAsync(connection, Ct));
        foreach (string table in new[] { "projects", "topics", "tasks", "follow_ups" })
        {
            Assert.Equal(0L, await connection.ExecuteScalarAsync<long>(new CommandDefinition("SELECT COUNT(*) FROM " + table, cancellationToken: Ct)));
        }
    }

    [Fact]
    public async Task SecondRun_ChangesNothing()
    {
        await using DbConnection connection = await OpenAsync();
        SchemaMigrator migrator = new(_dialect);
        await migrator.MigrateAsync(connection, Ct);
        string schemaBefore = await SchemaTextAsync(connection);

        int version = await migrator.MigrateAsync(connection, Ct);

        Assert.Equal(1, version);
        Assert.Equal(1L, await connection.ExecuteScalarAsync<long>(new CommandDefinition("SELECT COUNT(*) FROM schema_version", cancellationToken: Ct)));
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

        int version = await new SchemaMigrator(_dialect).MigrateAsync(connection, Ct);

        Assert.Equal(1, version);
    }

    [Fact]
    public async Task NewerDatabase_Throws()
    {
        await using DbConnection connection = await OpenAsync();
        await new SchemaMigrator(_dialect).MigrateAsync(connection, Ct);
        await connection.ExecuteAsync(new CommandDefinition("INSERT INTO schema_version (version) VALUES (99)", cancellationToken: Ct));

        StorageException error = await Assert.ThrowsAsync<StorageException>(() => new SchemaMigrator(_dialect).MigrateAsync(connection, Ct));

        Assert.Contains("newer version of Enigma.WorkTracker", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FailingMigration_IsRolledBack()
    {
        await using DbConnection connection = await OpenAsync();
        SchemaMigrator broken = new(_dialect, [new SchemaMigration(1, _ => ["CREATE TABLE probe (id TEXT NOT NULL)", "THIS IS NOT SQL"])]);

        await Assert.ThrowsAnyAsync<DbException>(() => broken.MigrateAsync(connection, Ct));

        Assert.Equal(0, await SchemaMigrator.ReadVersionAsync(connection, Ct));
        Assert.Equal(0L, await connection.ExecuteScalarAsync<long>(new CommandDefinition("SELECT COUNT(*) FROM sqlite_master WHERE name = 'probe'", cancellationToken: Ct)));
    }

    private async Task<DbConnection> OpenAsync()
    {
        DbConnection connection = _dialect.CreateConnection(_connectionString);
        await connection.OpenAsync(Ct);
        return connection;
    }

    private static async Task<string> SchemaTextAsync(DbConnection connection)
        => string.Join("\n", await connection.QueryAsync<string>(new CommandDefinition("SELECT sql FROM sqlite_master ORDER BY name", cancellationToken: Ct)));
}
