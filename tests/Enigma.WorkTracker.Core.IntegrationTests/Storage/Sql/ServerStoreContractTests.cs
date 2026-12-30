using System;
using System.Data.Common;
using System.Threading.Tasks;
using Dapper;
using Enigma.WorkTracker.Core.Storage;
using Enigma.WorkTracker.Core.Storage.Sql;
using Enigma.WorkTracker.Core.UnitTests.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.WorkTracker.Core.IntegrationTests.Storage.Sql;

/// <summary>
/// The store contract on a database server. Skipped unless <see cref="EnvironmentVariable"/> holds a connection
/// string to a database the tests may fill and empty; the five tables are dropped when each test ends.
/// </summary>
public abstract class ServerStoreContractTests : WorkTrackerStoreContractTests, IAsyncDisposable
{
    private static readonly string[] Tables = ["tasks", "follow_ups", "topics", "projects", "schema_version"];

    protected abstract string EnvironmentVariable { get; }

    protected abstract SqlDialect Dialect { get; }

    private string? ConnectionString => Environment.GetEnvironmentVariable(EnvironmentVariable);

    public async ValueTask DisposeAsync()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            return;
        }

        await using (DbConnection connection = Dialect.CreateConnection(ConnectionString))
        {
            await connection.OpenAsync();
            foreach (string table in Tables)
            {
                await connection.ExecuteAsync("DROP TABLE IF EXISTS " + table);
            }
        }

        Dialect.ClearPool(ConnectionString);
        GC.SuppressFinalize(this);
    }

    protected override Task<IWorkTrackerStore> CreateStoreAsync() => Task.FromResult(NewStore());

    protected override Task<IWorkTrackerStore> ReopenStoreAsync() => Task.FromResult(NewStore());

    private IWorkTrackerStore NewStore()
    {
        Assert.SkipUnless(
            !string.IsNullOrWhiteSpace(ConnectionString),
            $"Set {EnvironmentVariable} to a {Dialect.Name} connection string to run these tests.");
        return new SqlWorkTrackerStore(Dialect, ConnectionString!, NullLogger<SqlWorkTrackerStore>.Instance);
    }
}
