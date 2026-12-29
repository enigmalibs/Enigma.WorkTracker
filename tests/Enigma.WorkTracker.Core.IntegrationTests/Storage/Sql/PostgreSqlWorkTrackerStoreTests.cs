using Enigma.WorkTracker.Core.Storage.Sql;

namespace Enigma.WorkTracker.Core.IntegrationTests.Storage.Sql;

/// <summary>The store contract on PostgreSQL; skipped unless <c>WORKTRACKER_TEST_POSTGRES</c> is set.</summary>
public sealed class PostgreSqlWorkTrackerStoreTests : ServerStoreContractTests
{
    protected override string EnvironmentVariable => "WORKTRACKER_TEST_POSTGRES";

    protected override SqlDialect Dialect { get; } = new PostgreSqlDialect();
}
