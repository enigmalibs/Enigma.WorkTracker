using System;
using System.IO;
using System.Linq;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.Storage.Sql;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Storage.Sql;

public sealed class SqlDialectTests
{
    private static readonly string DataDirectory = Path.Combine(Path.GetTempPath(), "worktracker-data");

    private static TableDefinition FollowUps => SqlSchema.Tables.Single(table => table.Name == "follow_ups");

    [Fact]
    public void Sqlite_CreateTable_FollowUps()
    {
        Assert.Equal(
            "CREATE TABLE IF NOT EXISTS follow_ups (id TEXT NOT NULL PRIMARY KEY, topic_id TEXT NOT NULL, occurred_at TEXT NOT NULL, " +
            "date_precision TEXT NOT NULL, title TEXT NOT NULL, description TEXT NULL, created_at TEXT NOT NULL, updated_at TEXT NOT NULL)",
            new SqliteDialect().CreateTableStatement(FollowUps));
    }

    [Fact]
    public void Sqlite_CreateTable_SchemaVersion()
    {
        Assert.Equal(
            "CREATE TABLE IF NOT EXISTS schema_version (version INTEGER NOT NULL)",
            new SqliteDialect().CreateTableStatement(SqlSchema.VersionTable));
    }

    [Fact]
    public void Sqlite_Name()
    {
        Assert.Equal("SQLite", new SqliteDialect().Name);
    }

    [Fact]
    public void Sqlite_PrepareConnectionString_ResolvesARelativePath_AgainstTheDataFolder()
    {
        string prepared = new SqliteDialect().PrepareConnectionString("Data Source=sub/worktracker.db;Cache=Shared", DataDirectory);

        SqliteConnectionStringBuilder builder = new(prepared);
        Assert.Equal(Path.GetFullPath(Path.Combine(DataDirectory, "sub", "worktracker.db")), builder.DataSource);
        Assert.Equal(SqliteCacheMode.Shared, builder.Cache);
    }

    [Fact]
    public void Sqlite_PrepareConnectionString_KeepsAnAbsolutePath()
    {
        string file = Path.Combine(Path.GetTempPath(), "elsewhere", "data.db");

        string prepared = new SqliteDialect().PrepareConnectionString($"Data Source={file}", DataDirectory);

        Assert.Equal(file, new SqliteConnectionStringBuilder(prepared).DataSource);
    }

    [Theory]
    [InlineData("Data Source=:memory:")]
    [InlineData("Data Source=file:shared.db?mode=memory&cache=shared")]
    public void Sqlite_PrepareConnectionString_PassesMemoryAndUrisThrough(string connectionString)
    {
        Assert.Equal(connectionString, new SqliteDialect().PrepareConnectionString(connectionString, DataDirectory));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Mode=ReadWriteCreate")]
    [InlineData("Data Source=   ")]
    public void Sqlite_PrepareConnectionString_WithoutDataSource_Throws(string connectionString)
    {
        StorageException error = Assert.Throws<StorageException>(() => new SqliteDialect().PrepareConnectionString(connectionString, DataDirectory));

        Assert.Equal("The SQLite connection string has no Data Source.", error.Message);
    }

    [Theory]
    [InlineData("this is not a connection string")]
    [InlineData("Data Source=x;Nonsense=1")]
    public void Sqlite_PrepareConnectionString_Unparsable_Throws(string connectionString)
    {
        StorageException error = Assert.Throws<StorageException>(() => new SqliteDialect().PrepareConnectionString(connectionString, DataDirectory));

        Assert.StartsWith("The SQLite connection string is not valid: ", error.Message, StringComparison.Ordinal);
        Assert.IsType<ArgumentException>(error.InnerException, exactMatch: false);
    }

    [Fact]
    public void Sqlite_Describe_NamesTheFile()
    {
        string file = Path.Combine(DataDirectory, "worktracker.db");

        Assert.Equal($"SQLite database {file}", new SqliteDialect().Describe($"Data Source={file};Password=secret"));
        Assert.Equal("SQLite database (connection settings unreadable)", new SqliteDialect().Describe("garbage"));
    }
}
