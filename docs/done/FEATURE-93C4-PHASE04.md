# FEATURE-93C4-PHASE04 — Database drivers

## Summary

The three database drivers go to their latest versions. Running the storage tests on real PostgreSQL and MariaDB
servers for the first time showed two errors that 2.2.0 has too, whatever the driver version. Both are fixed here.

## Files/modules touched

- Modified: `Directory.Packages.props`, `README.md`
- Modified: `src/Enigma.WorkTracker.Core/Storage/Sql/`: `SqlWorkTrackerStore.cs`, `Rows.cs`, `RowMapper.cs`
- Modified: `tests/Enigma.WorkTracker.Core.UnitTests/Storage/Sql/RowMapperTests.cs`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-93C4.md`

## Packages

| Package(s) | Old | New | Licence |
|---|---|---|---|
| Microsoft.Data.Sqlite, .Core | 10.0.16 | 11.0.1 | MIT |
| Npgsql | 10.0.4 | 11.0.0 | PostgreSQL |
| MySqlConnector | 3.0.0 | 3.1.1 | MIT |
| SQLitePCLRaw.bundle_e_sqlite3, .core, .provider.e_sqlite3 (transitive) | 2.1.14 | 3.0.5 | Apache-2.0 |
| SQLitePCLRaw.config.e_sqlite3 (transitive, new) | — | 3.0.5 | Apache-2.0 |
| SQLite (transitive, new; replaces SQLitePCLRaw.lib.e_sqlite3) | — | 3.53.4 | Public domain |

`dotnet list package --outdated` has nothing left to list in any of the 8 projects.

## Deviations & follow-ups

- **Fixed, not in the plan: follow-ups could not be read on MariaDB.** The column alias `Precision` is a reserved word
  there, so every query that reads a follow-up failed. The alias is now `DatePrecision`; the column keeps its name, so
  no database changes. The word is reserved in MySQL and SQL Server as well, so they most likely failed the same way.
- **Fixed, not in the plan: the open tasks could not be listed on PostgreSQL**, which the reminders do. Dapper passes a
  list to Npgsql as one array, which `NOT IN` does not take. The query now has one parameter per status.
- **Connection strings that worked and are now refused**, for the release notes. The application says which setting is
  the problem, and does not crash:
  - PostgreSQL, `Multiplexing` or `Write Coalescing Buffer Threshold Bytes`, even turned off: "The PostgreSQL connection
    settings are not valid: Couldn't set multiplexing".
  - MariaDB, `SslMode=VerifyFull` with a certificate the computer does not trust: "The MySQL database reported an error:
    SSL Authentication Error". 3.0.0 accepted it.
- **Not run: SQL Server and MySQL itself**, which have no server here. On a database the tests may fill and empty:
  `WORKTRACKER_TEST_SQLSERVER="…" dotnet test --project tests/Enigma.WorkTracker.Core.IntegrationTests/Enigma.WorkTracker.Core.IntegrationTests.csproj`,
  and the same with `WORKTRACKER_TEST_MYSQL`.

## Build/test evidence

- Baseline: see `docs/done/FEATURE-93C4-PHASE01.md`, where the server tests are skipped.
- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors.
- Whole suite, with PostgreSQL 19.0 and MariaDB 12.3.4 run from their archives on loopback: 1334 total, 1292 passed,
  42 skipped (33 of them SQL Server), 0 failed.
- Before the fixes, 19 of those tests failed (18 on MariaDB, 1 on PostgreSQL). The same 19 fail on 2.2.0's source with
  the old drivers. One fix cycle.
- A SQLite file written with 10.0.16 is read and written with 11.0.1, and then read again with 10.0.16.
- Published for linux-x64 and win-x64: exit 0, with `libe_sqlite3.so` and `e_sqlite3.dll` in the folders. The Windows
  build was not started: there is no Windows here.
- `--vulnerable --include-transitive`: no vulnerable package in the 8 projects.

## Documentation sweep

- `README.md`, "What was tested": PostgreSQL and MariaDB have now been run; SQL Server and MySQL have not.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Two errors that 2.2.0 already has | Fixed in this phase | A few lines, proven by the tests this phase runs, and they break the engines whose drivers it updates | A `BUG` item for later, releasing with them known |
| The reserved alias | Rename it | The same statement on every engine | Quote it, which each engine does differently |
| The list of closed statuses | One parameter per status | The same statement on every engine | `<> ALL(…)`, for PostgreSQL only |
