using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Core.Settings;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.Storage.Json;
using Enigma.WorkTracker.Core.Storage.Sql;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.WorkTracker.Core.UnitTests.Storage;

public sealed class WorkTrackerStoreFactoryTests : IDisposable
{
    private readonly AppPaths _paths = new(Path.Combine(Path.GetTempPath(), "worktracker-factory-" + Guid.NewGuid().ToString("N")));
    private readonly WorkTrackerStoreFactory _factory;

    public WorkTrackerStoreFactoryTests()
    {
        _factory = new WorkTrackerStoreFactory(_paths, new PlainSecretProtector(), NullLoggerFactory.Instance);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        if (Directory.Exists(_paths.RootDirectory))
        {
            Directory.Delete(_paths.RootDirectory, recursive: true);
        }
    }

    [Fact]
    public async Task Json_DefaultsToTheDataDirectory()
    {
        await using IWorkTrackerStore store = _factory.Create(new StorageSettings());

        JsonWorkTrackerStore json = Assert.IsType<JsonWorkTrackerStore>(store);
        Assert.Equal(_paths.DefaultDataDirectory, json.DataDirectory);
        Assert.Equal($"JSON files in {_paths.DefaultDataDirectory}", _factory.Describe(new StorageSettings()));
    }

    [Fact]
    public async Task Json_UsesTheConfiguredDirectory()
    {
        string directory = Path.Combine(_paths.RootDirectory, "elsewhere");

        await using IWorkTrackerStore store = _factory.Create(new StorageSettings { JsonDirectory = directory });

        Assert.Equal(directory, Assert.IsType<JsonWorkTrackerStore>(store).DataDirectory);
    }

    [Theory]
    [InlineData(StorageProviderKind.Sqlite, "Data Source=x.db", typeof(SqliteDialect))]
    [InlineData(StorageProviderKind.PostgreSql, "Host=db.invalid;Database=worktracker", typeof(PostgreSqlDialect))]
    [InlineData(StorageProviderKind.SqlServer, "Server=db.invalid;Database=worktracker", typeof(SqlServerDialect))]
    [InlineData(StorageProviderKind.MySql, "Server=db.invalid;Database=worktracker", typeof(MySqlDialect))]
    public async Task EveryDatabaseProvider_GetsASqlStore_WithoutOpeningAConnection(StorageProviderKind provider, string connectionString, Type dialect)
    {
        // The hosts do not resolve: opening a connection here would fail the test.
        await using IWorkTrackerStore store = _factory.Create(new StorageSettings { Provider = provider, ConnectionString = connectionString });

        Assert.IsType(dialect, Assert.IsType<SqlWorkTrackerStore>(store).Dialect);
    }

    [Fact]
    public async Task Sqlite_WithoutConnectionString_UsesWorkTrackerDbInTheDataFolder()
    {
        StorageSettings settings = new() { Provider = StorageProviderKind.Sqlite };
        await using (IWorkTrackerStore store = _factory.Create(settings))
        {
            await store.InitializeAsync(Ct);
        }

        string expected = Path.Combine(_paths.DefaultDataDirectory, "worktracker.db");
        Assert.True(File.Exists(expected));
        Assert.Equal($"SQLite database {expected}", _factory.Describe(settings));
    }

    [Fact]
    public async Task Sqlite_RelativeDataSource_IsResolvedAgainstTheDataFolder()
    {
        StorageSettings settings = new() { Provider = StorageProviderKind.Sqlite, ConnectionString = "Data Source=sub/mine.db;Pooling=False" };
        await using (IWorkTrackerStore store = _factory.Create(settings))
        {
            await store.InitializeAsync(Ct);
        }

        string expected = Path.Combine(_paths.DefaultDataDirectory, "sub", "mine.db");
        Assert.True(File.Exists(expected));
        Assert.Equal($"SQLite database {expected}", _factory.Describe(settings));
    }

    [Theory]
    [InlineData(StorageProviderKind.PostgreSql, "PostgreSQL")]
    [InlineData(StorageProviderKind.SqlServer, "SQL Server")]
    [InlineData(StorageProviderKind.MySql, "MySQL")]
    public void ServerEngine_WithoutConnectionString_Throws(StorageProviderKind provider, string name)
    {
        StorageException error = Assert.Throws<StorageException>(() => _factory.Create(new StorageSettings { Provider = provider, ConnectionString = "  " }));

        Assert.Equal($"No connection string is configured for {name}.", error.Message);
        Assert.Equal($"{name} database (connection settings unreadable)", _factory.Describe(new StorageSettings { Provider = provider }));
    }

    [Fact]
    public async Task ConnectionString_IsUsed_ProtectedOrNot()
    {
        await using IWorkTrackerStore clear = _factory.Create(new StorageSettings { Provider = StorageProviderKind.PostgreSql, ConnectionString = "Host=db;Database=worktracker" });
        await using IWorkTrackerStore saved = _factory.Create(new StorageSettings { Provider = StorageProviderKind.PostgreSql, ConnectionString = "plain:Host=db;Database=worktracker" });

        Assert.IsType<PostgreSqlDialect>(Assert.IsType<SqlWorkTrackerStore>(clear).Dialect);
        Assert.IsType<PostgreSqlDialect>(Assert.IsType<SqlWorkTrackerStore>(saved).Dialect);
        Assert.Equal("PostgreSQL database worktracker on db", _factory.Describe(new StorageSettings { Provider = StorageProviderKind.PostgreSql, ConnectionString = "plain:Host=db;Database=worktracker;Password=secret" }));
    }

    [Theory]
    [InlineData(StorageProviderKind.SqlServer, @"plain:Server=sql01\INST;Database=worktracker;User ID=me;Password=Pa55w0rd!", @"SQL Server database worktracker on sql01\INST")]
    [InlineData(StorageProviderKind.MySql, "plain:Server=mysql.local;Database=worktracker;User ID=me;Password=Pa55w0rd!", "MySQL database worktracker on mysql.local")]
    public void Describe_OfAServerTarget_NeverContainsThePassword(StorageProviderKind provider, string connectionString, string expected)
    {
        string description = _factory.Describe(new StorageSettings { Provider = provider, ConnectionString = connectionString });

        Assert.Equal(expected, description);
        Assert.DoesNotContain("Pa55w0rd", description, StringComparison.Ordinal);
    }

    [Fact]
    public void Describe_OfAnUnreadableConnectionString_SaysSo()
    {
        Assert.Equal(
            "SQLite database (connection settings unreadable)",
            _factory.Describe(new StorageSettings { Provider = StorageProviderKind.Sqlite, ConnectionString = "not a connection string" }));
        Assert.Equal(
            "MySQL database (connection settings unreadable)",
            _factory.Describe(new StorageSettings { Provider = StorageProviderKind.MySql, ConnectionString = "dpapi:%%%" }));
    }

    [Fact]
    public void ProtectSecrets_ProtectsAClearValue_AndLeavesOthersAlone()
    {
        StorageSettings protectedOnce = _factory.ProtectSecrets(new StorageSettings { Provider = StorageProviderKind.PostgreSql, ConnectionString = "Host=db" });

        Assert.Equal("plain:Host=db", protectedOnce.ConnectionString);
        Assert.Equal("plain:Host=db", _factory.ProtectSecrets(protectedOnce).ConnectionString);
        Assert.Equal("dpapi:AAAA", _factory.ProtectSecrets(new StorageSettings { ConnectionString = "dpapi:AAAA" }).ConnectionString);
        Assert.Null(_factory.ProtectSecrets(new StorageSettings()).ConnectionString);
    }

    [Fact]
    public void ProtectSecrets_ProtectsASqliteConnectionString()
    {
        StorageSettings settings = new() { Provider = StorageProviderKind.Sqlite, ConnectionString = "Data Source=mine.db" };

        Assert.Equal("plain:Data Source=mine.db", _factory.ProtectSecrets(settings).ConnectionString);
    }

    [Fact]
    public void SecretsAreEncrypted_FollowsTheProtector()
    {
        Assert.False(_factory.SecretsAreEncrypted);
    }
}
