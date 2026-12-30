using Enigma.WorkTracker.Core.Storage.Sql;

namespace Enigma.WorkTracker.Core.IntegrationTests.Storage.Sql;

/// <summary>The store contract on SQL Server; skipped unless <c>WORKTRACKER_TEST_SQLSERVER</c> is set.</summary>
public sealed class SqlServerWorkTrackerStoreTests : ServerStoreContractTests
{
    protected override string EnvironmentVariable => "WORKTRACKER_TEST_SQLSERVER";

    protected override SqlDialect Dialect { get; } = new SqlServerDialect();
}
