# FEATURE-7CD8-PHASE02 — SQL storage on SQLite

## Summary

Added the SQL storage on SQLite, built on a dialect seam that replaces Beacon's connection factories:
- `TableDefinition` describes tables in engine-neutral terms.
- `SqlDialect` renders the column types and an idempotent `CREATE TABLE`, creates connections,
  describes a target without its credentials, and clears the pool.
- `SqliteDialect` implements the seam for SQLite. It resolves a relative `Data Source` against the data
  folder and passes `:memory:` and `file:` URIs through unchanged.

`SqlSchema` declares the five tables. The ported `SchemaMigrator` takes a dialect and renders each
migration through it. `Rows` and `RowMapper` cover the four entities and add tags (JSON array) and
local date-times (`yyyy-MM-dd'T'HH:mm`, no zone). `SqlWorkTrackerStore` is the Dapper store over any
dialect, with one connection per call.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Core/Storage/Sql/TableDefinition.cs`, `SqlDialect.cs`, `SqliteDialect.cs`,
  `SqlSchema.cs`, `SchemaMigrator.cs`, `Rows.cs`, `RowMapper.cs`, `SqlWorkTrackerStore.cs`
- `tests/Enigma.WorkTracker.Core.UnitTests/Storage/Sql/RowMapperTests.cs`, `SchemaMigratorTests.cs`,
  `SqliteWorkTrackerStoreTests.cs`, `SqlDialectTests.cs`

Modified: `tests/…/Storage/WorkTrackerStoreContractTests.cs` (order test), `docs/roadmap.md`,
`docs/plan/FEATURE-7CD8.md`.

## Deviations & follow-ups

- **List order.** Every `GetAllAsync` runs `ORDER BY created_at, id`, following Beacon's tasks and
  follow-ups, because a SQL table has no insertion order. The contract test
  `GetAll_KeepsTheInsertionOrder_InEveryRepository` now creates its items in time order (`CreatedAt` +
  *i* minutes). Insertion order and creation order then coincide on JSON and on every SQL engine. The
  services sort every list themselves, so nothing depends on store order. This settles the follow-up
  recorded in `FEATURE-7CD8-PHASE01.md` for SQL Server and MySQL.
- `SqlWorkTrackerStore` shares three private helpers (`QueryAllAsync`, `QueryOneAsync`,
  `ExecuteAsync`) across its four repositories. Beacon repeated the same lambdas in each repository.
- `SqlWorkTrackerStore.DisposeAsync` logs and ignores the `ArgumentException` thrown by `ClearPool` for
  a connection string the provider cannot parse. Such a string never opened a pooled connection, and
  disposal must not throw.
- `SqliteDialect.CreateConnection` wraps a failure to create the database folder (`IOException`,
  `UnauthorizedAccessException`) in a `StorageException`, as the JSON store does for its folder.
- `SqliteDialect.Describe` returns `SQLite database (connection settings unreadable)` for an unparsable
  string, the same wording the plan gives the server dialects.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Order of `GetAllAsync` in SQL | `created_at, id` on all four tables | Deterministic and portable; equals insertion order for data the services write |
| JSON encoder for tags | `JavaScriptEncoder.Create(UnicodeRanges.All)` | Accented tags stay readable in the column; still escapes `"` and HTML characters |
| `null` JSON or a null element in `tags` | `StorageException` (invalid) | The store always writes an array of strings; anything else is corrupt data |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- Fix cycles: 1, for a compile error in a test helper (`Task<SqlWorkTrackerStore>` was not converted to
  `Task<IWorkTrackerStore>`).
- `dotnet build`: 0 warnings, 0 errors.
- `dotnet test`: total 274, succeeded 274, failed 0, skipped 0 (72 new). The whole store contract runs
  on SQLite with `Pooling=False`.
- A ripgrep search of `src/` and `tests/` for `IDbConnectionFactory` and `DatabaseProvider` finds
  nothing.
- By inspection of `SqlWorkTrackerStore.cs`: every SQL text is a `const` built from constants, and every
  value is a `@Name` parameter. The only interpolated strings are exception messages.
- New tests:
  - the exact SQLite `CREATE TABLE` for `follow_ups` and `schema_version`;
  - `PrepareConnectionString` for a relative path, an absolute path, `:memory:`, a `file:` URI, a
    missing `Data Source` and an unparsable string;
  - running `MigrateAsync` twice changes nothing (same `sqlite_master` text);
  - an interrupted migration runs again;
  - tags and local date-time round trips and their invalid forms;
  - a malformed connection string and a corrupt stored value both fail with `StorageException`.
