using System;
using System.Data;
using System.Data.Common;
using System.IO;
using System.Linq;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.Storage.Sql;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Storage.Sql;

public sealed class SqlDialectTests
{
    private static readonly string DataDirectory = Path.Combine(Path.GetTempPath(), "worktracker-data");

    private static TableDefinition FollowUps => SqlSchema.Tables.Single(table => table.Name == "follow_ups");

    private static ColumnDefinition TaskKind => SqlSchema.Tables.Single(table => table.Name == "tasks").Columns.Single(column => column.Name == "kind");

    [Fact]
    public void Sqlite_CreateTable_FollowUps()
    {
        Assert.Equal(
            "CREATE TABLE IF NOT EXISTS follow_ups (id TEXT NOT NULL PRIMARY KEY, topic_id TEXT NOT NULL, occurred_at TEXT NOT NULL, " +
            "date_precision TEXT NOT NULL, title TEXT NOT NULL, description TEXT NULL, created_at TEXT NOT NULL, updated_at TEXT NOT NULL, " +
            "kind TEXT NULL)",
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

    [Fact]
    public void PostgreSql_CreateTable()
    {
        PostgreSqlDialect dialect = new();

        Assert.Equal(
            "CREATE TABLE IF NOT EXISTS follow_ups (id VARCHAR(36) NOT NULL PRIMARY KEY, topic_id VARCHAR(36) NOT NULL, " +
            "occurred_at VARCHAR(32) NOT NULL, date_precision VARCHAR(20) NOT NULL, title VARCHAR(200) NOT NULL, " +
            "description TEXT NULL, created_at VARCHAR(32) NOT NULL, updated_at VARCHAR(32) NOT NULL, kind VARCHAR(32) NULL)",
            dialect.CreateTableStatement(FollowUps));
        Assert.Equal("CREATE TABLE IF NOT EXISTS schema_version (version INTEGER NOT NULL)", dialect.CreateTableStatement(SqlSchema.VersionTable));
    }

    [Fact]
    public void SqlServer_CreateTable()
    {
        SqlServerDialect dialect = new();

        Assert.Equal(
            "IF OBJECT_ID(N'follow_ups', N'U') IS NULL CREATE TABLE follow_ups (id NVARCHAR(36) NOT NULL PRIMARY KEY, " +
            "topic_id NVARCHAR(36) NOT NULL, occurred_at NVARCHAR(32) NOT NULL, date_precision NVARCHAR(20) NOT NULL, " +
            "title NVARCHAR(200) NOT NULL, description NVARCHAR(MAX) NULL, created_at NVARCHAR(32) NOT NULL, " +
            "updated_at NVARCHAR(32) NOT NULL, kind NVARCHAR(32) NULL)",
            dialect.CreateTableStatement(FollowUps));
        Assert.Equal(
            "IF OBJECT_ID(N'schema_version', N'U') IS NULL CREATE TABLE schema_version (version INT NOT NULL)",
            dialect.CreateTableStatement(SqlSchema.VersionTable));
    }

    [Fact]
    public void MySql_CreateTable()
    {
        MySqlDialect dialect = new();

        Assert.Equal(
            "CREATE TABLE IF NOT EXISTS follow_ups (id VARCHAR(36) NOT NULL PRIMARY KEY, topic_id VARCHAR(36) NOT NULL, " +
            "occurred_at VARCHAR(32) NOT NULL, date_precision VARCHAR(20) NOT NULL, title VARCHAR(200) NOT NULL, " +
            "description LONGTEXT NULL, created_at VARCHAR(32) NOT NULL, updated_at VARCHAR(32) NOT NULL, kind VARCHAR(32) NULL) " +
            "DEFAULT CHARSET=utf8mb4",
            dialect.CreateTableStatement(FollowUps));
        Assert.Equal(
            "CREATE TABLE IF NOT EXISTS schema_version (version INT NOT NULL) DEFAULT CHARSET=utf8mb4",
            dialect.CreateTableStatement(SqlSchema.VersionTable));
    }

    [Fact]
    public void Sqlite_AddColumn()
    {
        Assert.Equal("ALTER TABLE tasks ADD COLUMN kind TEXT NULL", new SqliteDialect().AddColumnStatement("tasks", TaskKind));
    }

    [Fact]
    public void PostgreSql_AddColumn()
    {
        Assert.Equal("ALTER TABLE tasks ADD COLUMN kind VARCHAR(32) NULL", new PostgreSqlDialect().AddColumnStatement("tasks", TaskKind));
    }

    [Fact]
    public void SqlServer_AddColumn()
    {
        Assert.Equal("ALTER TABLE tasks ADD kind NVARCHAR(32) NULL", new SqlServerDialect().AddColumnStatement("tasks", TaskKind));
    }

    [Fact]
    public void MySql_AddColumn()
    {
        Assert.Equal("ALTER TABLE tasks ADD COLUMN kind VARCHAR(32) NULL", new MySqlDialect().AddColumnStatement("tasks", TaskKind));
    }

    [Fact]
    public void AddColumn_NotNullable_Throws()
    {
        ColumnDefinition required = new("kind", SqlColumnType.ShortText, 32);

        Assert.Throws<ArgumentException>(() => new SqliteDialect().AddColumnStatement("tasks", required));
    }

    [Fact]
    public void EveryDialect_RendersEveryTableOnOneLine()
    {
        foreach (SqlDialect dialect in AllDialects())
        {
            foreach (TableDefinition table in SqlSchema.Tables.Append(SqlSchema.VersionTable))
            {
                string statement = dialect.CreateTableStatement(table);
                Assert.DoesNotContain('\n', statement);
                Assert.Contains(table.Name, statement, StringComparison.Ordinal);
            }
        }
    }

    [Theory]
    [InlineData(StorageProviderKind.PostgreSql, "Host=db.example.com;Port=5433;Database=worktracker;Username=me;Password=s3cr3t!", "PostgreSQL database worktracker on db.example.com")]
    [InlineData(StorageProviderKind.SqlServer, @"Server=sql01\INST;Database=worktracker;User ID=me;Password=s3cr3t!;TrustServerCertificate=True", @"SQL Server database worktracker on sql01\INST")]
    [InlineData(StorageProviderKind.MySql, "Server=mysql.local;Port=3306;Database=worktracker;User ID=me;Password=s3cr3t!", "MySQL database worktracker on mysql.local")]
    public void Describe_NamesHostAndDatabase_NeverThePassword(StorageProviderKind provider, string connectionString, string expected)
    {
        string description = SqlDialects.For(provider).Describe(connectionString);

        Assert.Equal(expected, description);
        Assert.DoesNotContain("s3cr3t", description, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(StorageProviderKind.PostgreSql, "PostgreSQL")]
    [InlineData(StorageProviderKind.SqlServer, "SQL Server")]
    [InlineData(StorageProviderKind.MySql, "MySQL")]
    public void Describe_Unparsable_SaysSo(StorageProviderKind provider, string name)
    {
        SqlDialect dialect = SqlDialects.For(provider);

        Assert.Equal(name, dialect.Name);
        Assert.Equal($"{name} database (connection settings unreadable)", dialect.Describe("this is not a connection string"));
        Assert.Equal($"{name} database (connection settings unreadable)", dialect.Describe("Nonsense=1;Password=s3cr3t!"));
    }

    [Fact]
    public void CreateConnection_UsesTheProvidersConnectionType_WithoutOpeningIt()
    {
        using DbConnection postgreSql = new PostgreSqlDialect().CreateConnection("Host=localhost;Database=x");
        using DbConnection sqlServer = new SqlServerDialect().CreateConnection("Server=localhost;Database=x");
        using DbConnection mySql = new MySqlDialect().CreateConnection("Server=localhost;Database=x");

        Assert.IsType<Npgsql.NpgsqlConnection>(postgreSql);
        Assert.IsType<Microsoft.Data.SqlClient.SqlConnection>(sqlServer);
        Assert.IsType<MySqlConnector.MySqlConnection>(mySql);
        Assert.Equal(ConnectionState.Closed, sqlServer.State);
    }

    [Fact]
    public void SqlDialects_For_EachProvider()
    {
        Assert.IsType<SqliteDialect>(SqlDialects.For(StorageProviderKind.Sqlite));
        Assert.IsType<PostgreSqlDialect>(SqlDialects.For(StorageProviderKind.PostgreSql));
        Assert.IsType<SqlServerDialect>(SqlDialects.For(StorageProviderKind.SqlServer));
        Assert.IsType<MySqlDialect>(SqlDialects.For(StorageProviderKind.MySql));

        StorageException error = Assert.Throws<StorageException>(() => SqlDialects.For(StorageProviderKind.Json));
        Assert.Equal("The storage provider Json is not a database.", error.Message);
    }

    private static SqlDialect[] AllDialects() => [new SqliteDialect(), new PostgreSqlDialect(), new SqlServerDialect(), new MySqlDialect()];
}
