# FEATURE-7CD8-PHASE03 — PostgreSQL, SQL Server & MySQL

## Summary

Added the three server dialects as the dialect table specifies:
- `PostgreSqlDialect`: Npgsql, `VARCHAR`/`TEXT`/`INTEGER`.
- `SqlServerDialect`: Microsoft.Data.SqlClient, `NVARCHAR`/`NVARCHAR(MAX)`/`INT`, and an `OBJECT_ID`
  guard around `CREATE TABLE`.
- `MySqlDialect`: MySqlConnector, `VARCHAR`/`LONGTEXT`/`INT`, tables in `utf8mb4`.

Each `Describe` names the database and its host, never the credentials, and falls back to
`<Name> database (connection settings unreadable)`. `SqlDialects.For` maps a `StorageProviderKind` to
its dialect and refuses `Json`. The store contract now has a server variant for each engine, skipped
unless the engine's `WORKTRACKER_TEST_*` variable is set.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Core/Storage/Sql/PostgreSqlDialect.cs`, `SqlServerDialect.cs`,
  `MySqlDialect.cs`, `SqlDialects.cs`
- `tests/…/Storage/Sql/ServerStoreContractTests.cs` (shared base), `PostgreSqlWorkTrackerStoreTests.cs`,
  `SqlServerWorkTrackerStoreTests.cs`, `MySqlWorkTrackerStoreTests.cs`

Modified:
- `Directory.Packages.props`
- `src/Enigma.WorkTracker.Core/Enigma.WorkTracker.Core.csproj`
- `Storage/Sql/SqlDialect.cs`: adds `UnreadableDescription` and `IsParseFailure`
- `Storage/Sql/SqliteDialect.cs`: uses them
- `tests/…/Storage/Sql/SqlDialectTests.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-7CD8.md`

## Deviations & follow-ups

- **NuGet advisory.** `Microsoft.Data.SqlClient` 8.0.0, the latest version, depends on
  `Microsoft.Bcl.Cryptography` 10.0.15. That package has a high-severity advisory (GHSA-jhxf-6qff-p2jg,
  NU1903 as an error), and no SqlClient version without the advisory exists for net10.0.
  - Fix: pinned `Microsoft.Bcl.Cryptography` to the patched 10.0.16 with a direct `PackageReference` in
    Core, explained by a comment in `Directory.Packages.props`. The warning is not suppressed.
  - Follow-up: drop the pin once SqlClient depends on a patched version.
  - Rejected: SqlClient 7.1.2, a major version older, which would bring `Microsoft.Bcl.Cryptography`
    9.0.21 on net10.0.
- `dotnet add` placed the two packages in the "Extensions" group of `Directory.Packages.props` and
  dropped the file's final newline. Both were moved to the "Storage" group and the newline restored.
- The three server classes share one abstract base, `ServerStoreContractTests` (environment variable,
  skip, five-table cleanup), instead of three copies of Beacon's PostgreSQL class.
- `Describe` treats `ArgumentException`, `FormatException`, `InvalidCastException` and
  `OverflowException` from a provider's builder as "unreadable", because a bad value such as `Port=abc`
  can surface as any of them.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Fix for NU1903 | Pin the patched transitive package | Keeps the current SqlClient; fixes the advisory without suppressing it |
| `SqlDialects.For` instances | One shared instance per dialect | Dialects are stateless |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- `dotnet restore`: no NU19xx warning after the pin.
- `dotnet build`: 0 warnings, 0 errors.
- `dotnet test`: total 355, succeeded 286, failed 0, skipped 69. The 69 skips are exactly the three
  server contract classes, 23 tests each. Checked with the test executable:
  - `-noclass` on the three classes: total 286, skipped 0;
  - `-class` on the three classes: total 69, skipped 69.
- Contract run against a server:
  - PostgreSQL: **no**.
  - SQL Server: **no**.
  - MySQL: **no**.

  None of the variables is set, and no server was installed or started, as the plan requires. The three
  engines are verified by their statement tests only.
- Statement tests (`SqlDialectTests`):
  - the exact `CREATE TABLE` of `follow_ups` and `schema_version` for each dialect, every statement on
    one line;
  - `Describe` names host and database and never contains the password, for PostgreSQL, SQL Server and
    MySQL;
  - `Describe` of two unparsable strings;
  - the connection type of each dialect;
  - `SqlDialects.For` for the five providers.
- `Directory.Packages.props` holds one `PackageVersion` each for `Microsoft.Data.SqlClient` (8.0.0) and
  `MySqlConnector` (3.0.0), plus the `Microsoft.Bcl.Cryptography` pin.
