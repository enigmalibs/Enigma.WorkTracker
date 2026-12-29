using Enigma.WorkTracker.Core.Storage.Sql;

namespace Enigma.WorkTracker.Core.IntegrationTests.Storage.Sql;

/// <summary>The store contract on MySQL / MariaDB; skipped unless <c>WORKTRACKER_TEST_MYSQL</c> is set.</summary>
public sealed class MySqlWorkTrackerStoreTests : ServerStoreContractTests
{
    protected override string EnvironmentVariable => "WORKTRACKER_TEST_MYSQL";

    protected override SqlDialect Dialect { get; } = new MySqlDialect();
}
