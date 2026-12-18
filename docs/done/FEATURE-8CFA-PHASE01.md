# FEATURE-8CFA-PHASE01 — Kind in the domain and the stores

## Summary

- **New enum `ActivityKind`** (19 members, `General` = 0), one set for tasks and follow-ups.
- **`Kind` added to the four records**, `General` by default: `TaskItem`, `TaskDraft`, `FollowUp`,
  `FollowUpDraft`.
- **Services:** `TaskService` and `FollowUpService` copy the kind on create and update, and reject an
  undefined value with "The kind is not valid.". `SetStatusAsync` and `AppendDescriptionAsync` keep it.
- **JSON store:** no code change. A file without `kind` loads as `General` through the property's
  initializer.
- **SQL stores:**
  - A nullable `kind` column on `tasks` and `follow_ups` (`SqlSchema.Tables` is the current schema).
  - **Migration 2** adds the column to a version-1 database. It probes each column before its
    transaction and skips one that exists, so an interrupted MySQL run is safe to repeat.
  - `SqlDialect.AddColumnStatement` renders `ALTER TABLE … ADD COLUMN`; SQL Server uses `ADD`.
  - `RowMapper` stores the kind by name; a `NULL` reads as `General`, and an unknown name throws
    `StorageException`.
- **README:** a database from an earlier version is upgraded at start.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Core/Domain/ActivityKind.cs`

Modified:
- `src/Enigma.WorkTracker.Core/Domain/`: `TaskItem.cs`, `TaskDraft.cs`, `FollowUp.cs`, `FollowUpDraft.cs`
- `src/Enigma.WorkTracker.Core/Services/`: `TaskService.cs`, `FollowUpService.cs`
- `src/Enigma.WorkTracker.Core/Storage/Sql/`: `Rows.cs`, `RowMapper.cs`, `SqlSchema.cs`, `SqlDialect.cs`,
  `SqlServerDialect.cs`, `SchemaMigrator.cs`, `SqlWorkTrackerStore.cs`
- `tests/Enigma.WorkTracker.Core.UnitTests/Storage/Sql/`: `SchemaMigratorTests.cs`,
  `SqlDialectTests.cs`, `RowMapperTests.cs`
- `tests/Enigma.WorkTracker.Core.UnitTests/Storage/`: `WorkTrackerStoreContractTests.cs`,
  `Json/JsonWorkTrackerStoreTests.cs`, `StorageTransferServiceTests.cs`
- `tests/Enigma.WorkTracker.Core.UnitTests/Services/`: `TaskServiceTests.cs`, `FollowUpServiceTests.cs`
- `README.md`, `docs/roadmap.md`, `docs/plan/FEATURE-8CFA.md`

## Deviations & follow-ups

- **The services never name `ActivityKind`.** They validate and copy `clean.Kind`, so a search for
  `ActivityKind` in Core finds the enum, the four records and `RowMapper.cs`, but not the two services.
  The behaviour the criterion targets is in place (search `Kind` in the services). I added no artificial
  reference.
- **`Kind` got a summary** ("What it is about; shown as an icon.") on each of the four records; the
  plan gave none.
- **The contract test is `Kind_RoundTrips_ForTasksAndFollowUps`.** It runs for JSON and SQLite. The
  three server-store copies are skipped without a server, like their neighbours.
- **Not run:** migration 2 on PostgreSQL, SQL Server and MySQL. Only SQLite runs in the default suite.
  Follow-up: run the server contract tests against real servers.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Kind tests in `RowMapperTests` | Separate tests per entity, plus null and unknown-name tests | One assertion per behaviour the plan lists |
| Version-1 tables in the migrator tests | Literal SQL with the original column types | The plan asks for literal version-1 SQL; `SqlSchema.Tables` now holds `kind` |
| JSON "without kind" file | Written by the store, then `kind` removed with `JsonNode` | The plan says to take the shape the store writes |

## Build/test evidence

Baseline: see `docs/done/FEATURE-E378.md` (clean, strict rule).

Green on the first run, with no fix cycle:
- `dotnet build`: Build succeeded, 0 warnings, 0 errors.
- `dotnet test`: total 698, succeeded 622, failed 0, skipped 76.
  - Before this phase: 675 total, 602 succeeded, 73 skipped.
  - 20 new tests pass. The 3 newly skipped are the server copies of the contract test.
- **New tests:**
  - `SqlDialectTests`: `Sqlite_AddColumn`, `PostgreSql_AddColumn`, `SqlServer_AddColumn`,
    `MySql_AddColumn`, `AddColumn_NotNullable_Throws`. The four `CREATE TABLE follow_ups` strings now
    end with `kind`.
  - `SchemaMigratorTests`: `ADatabaseAtVersion1_GainsTheKindColumns`,
    `AKindColumnAddedBeforeAnInterruption_IsNotAddedTwice`. Three tests now expect version 2.
  - `RowMapperTests`: `TaskKind_IsStoredByName`, `FollowUpKind_IsStoredByName`,
    `Kind_NullColumn_IsGeneral`, `Kind_UnknownName_ThrowsStorageException`.
  - `JsonWorkTrackerStoreTests`: `FilesWithoutAKind_LoadAsGeneral`.
  - `StorageTransferServiceTests`: `JsonToSqlite_AndBack_PreservesEverything` now checks a `Repair` task
    in both copies.
  - `TaskServiceTests`: `Create_And_Update_StoreTheKind`, `Create_And_Update_RejectAnUnknownKind`,
    `SetStatus_KeepsTheKind`.
  - `FollowUpServiceTests`: `Create_And_Update_StoreTheKind`, `Create_And_Update_RejectAnUnknownKind`,
    `AppendDescription_KeepsTheKind`.
- **By inspection:**
  - `SqlWorkTrackerStore.cs` has `kind` in `Columns`, `Insert` and `Update` of both repositories: six
    statements.
  - In `SchemaMigrator.cs`, the probes run before `BeginTransactionAsync`; the `ALTER TABLE` statements
    and the version insert run in the transaction.
- **Launch check:** the app was still running after 8 s. The newest log has 0 `[ERR]`/`[FTL]` lines.
- **§7 sweep:** the README server-database sentence gained the upgrade line (plan step 11); no other
  doc describes the schema.
