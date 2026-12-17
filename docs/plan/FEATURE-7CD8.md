# FEATURE-7CD8 — Storage back-ends

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase — `feature/feature-7cd8-phase01-json-storage`, `feature/feature-7cd8-phase02-sql-sqlite`, `feature/feature-7cd8-phase03-sql-server-engines`, `feature/feature-7cd8-phase04-storage-wiring`, `feature/feature-7cd8-phase05-storage-settings-ui`
**Run:** feature/2026-12-17-feature-0f8a-plus-6

## Objective

Store the work data in JSON files (the default) or in a SQL database: SQLite, PostgreSQL, SQL Server
or MySQL/MariaDB. Every database is configured by a connection string, SQLite included. The user
changes storage in Settings, can copy the data across, and the app stays usable when the configured
storage cannot be reached.

## Context & constraints

- Depends on `FEATURE-0F8A` (settings model, desktop shell) and `FEATURE-4B5E` (entities,
  `IWorkTrackerStore`, repositories, services, `InMemoryWorkTrackerStore`).
- Reference: `C:\Dev\EnigmaLibs\Enigma.Beacon\src\Enigma.Beacon.Core\Storage`,
  `…\Settings\SecretProtectors.cs`, their tests, and in the Desktop project `StartupService`,
  `AppRestart`, `StorageSettingsViewModel` and its view. **Never modify the Beacon repository.**
- Beacon's storage rules stay: repositories only store and load; no foreign keys; each SQL call opens
  its own connection; rows hold text and integers only; every `DbException` and `ArgumentException`
  is wrapped in `StorageException`; schema changes go through numbered migrations.
- Beacon's SQL schema is not portable (`CREATE TABLE IF NOT EXISTS` and the `TEXT` primary key fail
  on SQL Server and MySQL). This item replaces the connection factories by a dialect per engine.
- Two new packages, both MIT: `Microsoft.Data.SqlClient` and `MySqlConnector` (PHASE03).
- Paths are under `src/Enigma.WorkTracker.Core/` unless they start with `tests/`
  (`tests/Enigma.WorkTracker.Core.UnitTests/`) or the step names the Desktop project.

### Porting rules

They apply to every step that says "port".

1. Copy the named file from Beacon to the same relative path, with `Enigma.Beacon` replaced by
   `Enigma.WorkTracker` in folder, project and file names.
2. Rename inside the file: namespace `Enigma.Beacon` → `Enigma.WorkTracker`; a type or member prefix
   `Beacon` → `WorkTracker` (`JsonBeaconStore` → `JsonWorkTrackerStore`); "Enigma.Beacon" or
   "Beacon" in messages → "Enigma.WorkTracker" or "WorkTracker"; `beacon` in file names →
   `worktracker`; the prefix `BEACON_` of environment variables → `WORKTRACKER_`.
3. Keep the behaviour, the XML documentation and the code style. Remove only what the step lists.
4. If a ported file needs a type that no phase so far provides, and the step does not say what to do,
   port that type's file too and name it under *Deviations & follow-ups* in the completion record.

## Decisions

### Stored form

- JSON: four files in the data folder — `projects.json`, `topics.json`, `tasks.json`,
  `follow-ups.json` — each `{ "schemaVersion": 1, "items": [ … ] }`, written as Beacon writes them
  (camelCase, indented, enums as strings, whole file replaced through a temporary file). Tags are a
  JSON array of strings.
- SQL: five tables. Every value is text or an integer, as in Beacon: ids as 36-character GUID text,
  enums by name, timestamps `yyyy-MM-dd'T'HH:mm:ss.fff'Z'` (UTC), dates `yyyy-MM-dd`, booleans 0/1.
  New: `occurred_at` as `yyyy-MM-dd'T'HH:mm` (local wall-clock time, no zone) and `tags` as a JSON
  array in one text column — filtering happens in the services, so no tag table is needed.
- No index besides the primary keys. The data is personal-scale and every list is loaded whole.

| Table | Columns (type, length) — all `NOT NULL` unless marked null |
|---|---|
| `schema_version` | `version` Integer |
| `projects` | `id` Key, primary key · `name` Short 100 · `description` Long, null · `sort_order` Integer · `is_archived` Integer · `created_at` Short 32 · `updated_at` Short 32 |
| `topics` | `id` Key, primary key · `project_id` Key · `name` Short 100 · `description` Long, null · `sort_order` Integer · `is_archived` Integer · `created_at` Short 32 · `updated_at` Short 32 |
| `tasks` | `id` Key, primary key · `topic_id` Key · `title` Short 200 · `description` Long, null · `status` Short 20 · `priority` Short 20 · `requester` Short 200, null · `due_date` Short 32, null · `tags` Long · `created_at` Short 32 · `updated_at` Short 32 · `completed_at` Short 32, null |
| `follow_ups` | `id` Key, primary key · `topic_id` Key · `occurred_at` Short 32 · `date_precision` Short 20 · `title` Short 200 · `description` Long, null · `created_at` Short 32 · `updated_at` Short 32 |

### Dialects

One class per engine renders the column types and the `CREATE TABLE` statement, creates connections,
describes a target without its credentials and clears the connection pool.

| | SQLite | PostgreSQL | SQL Server | MySQL / MariaDB |
|---|---|---|---|---|
| Class | `SqliteDialect` | `PostgreSqlDialect` | `SqlServerDialect` | `MySqlDialect` |
| `Name` | `SQLite` | `PostgreSQL` | `SQL Server` | `MySQL` |
| Connection | `SqliteConnection` | `NpgsqlConnection` | `Microsoft.Data.SqlClient.SqlConnection` | `MySqlConnector.MySqlConnection` |
| Key | `TEXT` | `VARCHAR(36)` | `NVARCHAR(36)` | `VARCHAR(36)` |
| Short *n* | `TEXT` | `VARCHAR(n)` | `NVARCHAR(n)` | `VARCHAR(n)` |
| Long | `TEXT` | `TEXT` | `NVARCHAR(MAX)` | `LONGTEXT` |
| Integer | `INTEGER` | `INTEGER` | `INT` | `INT` |
| Create table | `CREATE TABLE IF NOT EXISTS t (…)` | same | `IF OBJECT_ID(N't', N'U') IS NULL CREATE TABLE t (…)` | `CREATE TABLE IF NOT EXISTS t (…) DEFAULT CHARSET=utf8mb4` |
| `Describe` | `SQLite database <full path>` | `PostgreSQL database <Database> on <Host>` | `SQL Server database <InitialCatalog> on <DataSource>` | `MySQL database <Database> on <Server>` |

- Column list format, the same for all: `name TYPE NOT NULL` or `name TYPE NULL`, the key column
  followed by ` PRIMARY KEY`, columns separated by `, `, one line per statement.
- Table creation is idempotent on every engine, because MySQL commits each DDL statement on its own:
  a migration interrupted half-way can simply run again.
- All statements use `@Name` parameters and plain `SELECT` / `INSERT` / `UPDATE` / `DELETE`; nothing
  else depends on the engine.
- Adding an engine later means: one `SqlDialect` subclass, one member of `StorageProviderKind`, one
  line in `SqlDialects.For`, one entry in the provider list of the settings page, and its package.

### Settings and behaviour

- `StorageSettings.ConnectionString` serves every database provider and is stored protected (DPAPI on
  Windows; plain text elsewhere, with a visible warning). It is never shown back to the user.
- SQLite: a blank connection string means `Data Source=worktracker.db`. A relative `Data Source` is
  resolved against the application's data folder, and the folder of the file is created. `:memory:`
  and `file:` URIs are passed through untouched (`:memory:` loses its data between calls and is not a
  supported choice).
- Server engines: the database must already exist; the app creates its tables in it.
- A shared database is last-writer-wins. There is no optimistic concurrency.
- Verification: the store contract runs on JSON and SQLite in every test run. The PostgreSQL,
  SQL Server and MySQL runs need a server and are skipped unless `WORKTRACKER_TEST_POSTGRES`,
  `WORKTRACKER_TEST_SQLSERVER` or `WORKTRACKER_TEST_MYSQL` holds a connection string to a database the
  tests may fill and empty. **Do not install or start a database server to satisfy a phase**; report
  in the completion record which of the three ran.

## PHASE01 — JSON file storage

**Status:** DONE
**Branch:** `feature/feature-7cd8-phase01-json-storage`

### Steps

1. Port `Storage/StorageException.cs`.
2. Port `Storage/Json/JsonFileCollection.cs` and add
   `Task<int> DeleteWhereAsync(Func<T, bool> predicate, CancellationToken cancellationToken = default)`:
   under the collection's lock, find the matching items; with none, return 0 without writing;
   otherwise remove them, write the file once, and on a failed write put every removed item back at
   its original position before rethrowing. Return the number removed.
3. Port `Storage/Json/JsonBeaconStore.cs` as `JsonWorkTrackerStore.cs` with four collections
   (`projects.json`, `topics.json`, `tasks.json`, `follow-ups.json`) implementing the four repository
   interfaces. `DeleteByProjectAsync` and `DeleteByTopicAsync` use `DeleteWhereAsync`.
4. Tests: port `tests/…/Storage/BeaconStoreContractTests.cs` as `WorkTrackerStoreContractTests.cs`
   (abstract, with `CreateStoreAsync` and `ReopenStoreAsync`). It must cover, for each of the four
   repositories: insert then get, get of an unknown id, update of a known and of an unknown id,
   delete of a known and of an unknown id, insertion order kept by `GetAllAsync`, data present after
   reopening. And: `DeleteByTopicAsync` removes only that topic's tasks or follow-ups and returns the
   count; `DeleteByProjectAsync` likewise for topics; a task with no tag and one with five tags; text
   with accents, emoji, quotes and line breaks; a follow-up description of 500 000 characters; the
   three follow-up precisions; every status and priority; null optional values.
   `TaskItem` holds a list, so compare tasks with `Assert.Equivalent(expected, actual, strict: true)`.
5. Port `tests/…/Storage/Json/JsonBeaconStoreTests.cs` as `JsonWorkTrackerStoreTests.cs` (the contract
   on a temporary folder, plus Beacon's file-level cases adapted to the four files). Add a case: a
   failed `DeleteWhereAsync` write leaves the collection unchanged in memory.

### Acceptance criteria

- `dotnet build`: 0 warnings, 0 errors. `dotnet test`: all pass, none skipped.
- By inspection of a file written by a test: the envelope has `schemaVersion` 1, a task's `tags` is a
  JSON array, a follow-up's `occurredAt` has no zone suffix.

## PHASE02 — SQL storage on SQLite

**Status:** TODO
**Branch:** `feature/feature-7cd8-phase02-sql-sqlite`

### Steps

Files under `Storage/Sql/`. Do **not** port `IDbConnectionFactory.cs`, `DatabaseProvider.cs`,
`SqliteConnectionFactory.cs` or `NpgsqlConnectionFactory.cs`.

1. Create `TableDefinition.cs`:
   ```csharp
   public enum SqlColumnType { Key, ShortText, LongText, Integer }
   public sealed record ColumnDefinition(string Name, SqlColumnType Type, int MaxLength = 0, bool IsNullable = false, bool IsPrimaryKey = false);
   public sealed record TableDefinition(string Name, IReadOnlyList<ColumnDefinition> Columns);
   ```
2. Create `SqlDialect.cs`:
   ```csharp
   public abstract class SqlDialect
   {
       public abstract string Name { get; }
       public abstract DbConnection CreateConnection(string connectionString);
       public abstract string Describe(string connectionString);
       public abstract void ClearPool(string connectionString);
       public virtual string PrepareConnectionString(string connectionString, string dataDirectory) => connectionString;
       public virtual string CreateTableStatement(TableDefinition table);   // CREATE TABLE IF NOT EXISTS …
       protected string RenderColumns(TableDefinition table);                // the column list format above
       protected abstract string TypeName(ColumnDefinition column);
   }
   ```
3. Create `SqliteDialect.cs` as the dialect table says. `PrepareConnectionString` parses with
   `SqliteConnectionStringBuilder` (an `ArgumentException` becomes a `StorageException` "The SQLite
   connection string is not valid: …"); an empty `DataSource` is a `StorageException` "The SQLite
   connection string has no Data Source."; `:memory:` and values starting with `file:` are returned
   unchanged; any other value becomes `Path.GetFullPath(dataSource, dataDirectory)`.
   `CreateConnection` creates the folder of an absolute file `DataSource` before returning the
   connection. `ClearPool` does what Beacon's `SqliteConnectionFactory.Dispose` does.
4. Create `SqlSchema.cs`: `VersionTable`, `Tables` (the four data tables of the table above, in the
   order projects, topics, tasks, follow_ups) and
   `Migrations = [ new SchemaMigration(1, dialect => [.. Tables.Select(dialect.CreateTableStatement)]) ]`,
   with `sealed record SchemaMigration(int Version, Func<SqlDialect, IReadOnlyList<string>> Statements)`.
5. Port `SchemaMigrator.cs` with constructors `(SqlDialect dialect)` and
   `(SqlDialect dialect, IReadOnlyList<SchemaMigration> migrations)`. The version table is created
   with `dialect.CreateTableStatement(SqlSchema.VersionTable)`; a migration's statements come from
   `migration.Statements(dialect)`. Keep one transaction per migration and the "newer version" error.
6. Port `Rows.cs` and `RowMapper.cs` for the four entities (`ProjectRow`, `TopicRow`, `TaskItemRow`,
   `FollowUpRow`). Add to `RowMapper`: `FromTags` / `ToTags` (JSON array through `System.Text.Json`;
   a null or blank column reads as no tag; invalid JSON is a `StorageException` through the existing
   `Invalid` helper), `FromLocalDateTime` / `ToLocalDateTime` (`yyyy-MM-dd'T'HH:mm`, invariant
   culture, `DateTimeKind.Unspecified`). Enums stay stored by name.
7. Port `SqlBeaconStore.cs` as `SqlWorkTrackerStore.cs`:
   `SqlWorkTrackerStore(SqlDialect dialect, string connectionString, ILogger<SqlWorkTrackerStore> logger)`.
   Connections come from `dialect.CreateConnection(connectionString)` and are disposed when opening
   fails. Four nested repositories; `DeleteByTopicAsync` and `DeleteByProjectAsync` are one `DELETE …
   WHERE topic_id = @TopicId` / `WHERE project_id = @ProjectId` returning the affected rows.
   `DisposeAsync` calls `dialect.ClearPool(connectionString)`.
8. Tests: port `tests/…/Storage/Sql/RowMapperTests.cs` (plus tags and local date-time round trips),
   `SchemaMigratorTests.cs` (on SQLite; add: running `MigrateAsync` twice changes nothing) and
   `SqliteBeaconStoreTests.cs` as `SqliteWorkTrackerStoreTests.cs` (the contract, a temporary folder,
   `Pooling=False`). Create `SqlDialectTests.cs` with, for SQLite: the exact `CREATE TABLE` text of
   `follow_ups`; `PrepareConnectionString` for a relative path, an absolute path, `:memory:`, a
   missing `Data Source` and an unparsable string.

### Acceptance criteria

- `dotnet build`: 0 warnings, 0 errors. `dotnet test`: all pass, none skipped.
- A search for `IDbConnectionFactory` and `DatabaseProvider` in `src/` and `tests/` finds nothing.
- By inspection of `SqlWorkTrackerStore.cs`: no SQL text is built from a value; every value is a
  parameter.

## PHASE03 — PostgreSQL, SQL Server & MySQL

**Status:** TODO
**Branch:** `feature/feature-7cd8-phase03-sql-server-engines`

### Steps

1. Add the two packages with `dotnet add src/Enigma.WorkTracker.Core package Microsoft.Data.SqlClient`
   and `dotnet add src/Enigma.WorkTracker.Core package MySqlConnector` (latest stable). Under Central
   Package Management the version lands in `Directory.Packages.props` and the `PackageReference` has
   no version. If the build then reports a NuGet vulnerability warning, move to a version without
   it; never suppress the warning.
2. Create `Storage/Sql/PostgreSqlDialect.cs`, `SqlServerDialect.cs` and `MySqlDialect.cs` as the
   dialect table says. `Describe` parses with the provider's connection-string builder and returns
   `"<Name> database (connection settings unreadable)"` when parsing throws. `ClearPool` calls the
   provider's static `ClearPool` on a new connection built from the connection string (for PostgreSQL,
   as Beacon's `NpgsqlConnectionFactory` does).
3. Create `Storage/Sql/SqlDialects.cs`: `static SqlDialect For(StorageProviderKind provider)`
   returning the dialect of `Sqlite`, `PostgreSql`, `SqlServer` and `MySql`, and throwing
   `StorageException` ("The storage provider … is not a database.") for `Json`.
4. Tests, in `tests/…/Storage/Sql/`:
   - Extend `SqlDialectTests.cs`: for each of the three dialects, the exact `CREATE TABLE` text of
     `follow_ups` and of `schema_version`; `Describe` returns host and database and never the
     password; `Describe` of an unparsable string; `SqlDialects.For` for the five providers.
   - Port `PostgreSqlBeaconStoreTests.cs` as `PostgreSqlWorkTrackerStoreTests.cs`
     (`WORKTRACKER_TEST_POSTGRES`), and create `SqlServerWorkTrackerStoreTests.cs`
     (`WORKTRACKER_TEST_SQLSERVER`) and `MySqlWorkTrackerStoreTests.cs` (`WORKTRACKER_TEST_MYSQL`) on
     the same pattern: the contract, skipped with `Assert.SkipUnless` when the variable is empty, the
     five tables dropped with `DROP TABLE IF EXISTS` when the test class is disposed.

### Acceptance criteria

- `dotnet build`: 0 warnings, 0 errors.
- `dotnet test`: no failure. The three server contract classes are reported skipped when their
  variable is unset, and pass when it is set.
- The completion record states, for each of PostgreSQL, SQL Server and MySQL, "contract run against a
  server: yes/no". An engine marked "no" is verified by its statement tests only.
- `Directory.Packages.props` holds one `PackageVersion` for each new package.

## PHASE04 — Storage settings & wiring

**Status:** TODO
**Branch:** `feature/feature-7cd8-phase04-storage-wiring`

### Steps

1. Port `Settings/SecretProtectors.cs` unchanged.
2. Port `Storage/BeaconStoreFactory.cs` as `WorkTrackerStoreFactory.cs` (`IWorkTrackerStoreFactory`
   with `SecretsAreEncrypted`, `Create`, `ProtectSecrets`, `Describe`):
   - `Create`: `Json` → `JsonWorkTrackerStore` on the JSON folder (default: the data folder). Any
     other provider → `SqlDialects.For(provider)`, the plain connection string passed through
     `dialect.PrepareConnectionString(…, paths.DefaultDataDirectory)`, then `SqlWorkTrackerStore`.
   - Plain connection string: a protected value is unprotected. A blank value is
     `Data Source=worktracker.db` for SQLite and a `StorageException`
     ("No connection string is configured for <Name>.") for the other engines.
   - `ProtectSecrets` protects `ConnectionString` when it is not blank and not already protected,
     whatever the provider.
   - `Describe`: `JSON files in <folder>`, or the dialect's `Describe` of the prepared connection
     string, or `"<Name> database (connection settings unreadable)"` when that throws
     `StorageException` or `ArgumentException`.
3. Port `Storage/UnavailableBeaconStore.cs` as `UnavailableWorkTrackerStore.cs` with the four
   repositories; the three `DeleteBy…` methods fail like the other members.
4. Port `Storage/StorageTransferService.cs`: the target must be empty in all four collections
   (otherwise `StorageException`); copy order projects, topics, tasks, follow-ups.
5. Port `Storage/StorageSwitchService.cs`. `Clean` clears `ConnectionString` for `Json` and
   `JsonDirectory` for a database provider. Beacon's rule "an empty PostgreSQL connection string keeps
   the saved one" now reads: an empty connection string keeps the saved one **when the provider is the
   one in use**; keep it where Beacon implements it.
6. Complete `ServiceCollectionExtensions.cs` from Beacon's `AddBeaconCore`: the secret protector by
   operating system, `IWorkTrackerStoreFactory`, `StorageTransferService`, `StorageSwitchService`,
   the store through `CreateStore` (an `UnavailableWorkTrackerStore` when the settings cannot be
   used), `DataWriteLock`, `IDataChangeNotifier`, `IProjectService`, `ITopicService`,
   `IWorkspaceService`, `ITaskService`, `IFollowUpService`, `IReminderService`. All singletons.
   No data-exchange service.
7. Tests: port `tests/…/Settings/SecretProtectorTests.cs`, `Storage/BeaconStoreFactoryTests.cs` (as
   `WorkTrackerStoreFactoryTests.cs`), `StorageSwitchServiceTests.cs`,
   `StorageTransferServiceTests.cs`, `UnavailableBeaconStoreTests.cs`. Add: the factory creates a SQL
   store for each of the four database providers (no connection is opened by `Create`); a blank
   SQLite connection string resolves to `<data folder>/worktracker.db`; a relative `Data Source` is
   resolved against the data folder; a blank connection string for the three server engines throws;
   `ProtectSecrets` protects a SQLite connection string; a transfer copies a project with two topics,
   tasks with tags and follow-ups of each precision from JSON to SQLite and back; and
   `tests/…/ServiceCollectionExtensionsTests.cs`: `new ServiceCollection().AddLogging().AddWorkTrackerCore(paths)`
   builds with `ValidateOnBuild = true` and resolves every service interface listed in step 6.

### Acceptance criteria

- `dotnet build`: 0 warnings, 0 errors. `dotnet test`: no failure; only the tests that need a server
  or a Windows-only API are skipped.
- A test proves that the description of a SQL Server and of a MySQL target does not contain the
  password of its connection string.
- By inspection: `WorkTrackerStoreFactory` names no engine-specific type; it goes through
  `SqlDialects.For`.

## PHASE05 — Storage settings UI & startup

**Status:** TODO
**Branch:** `feature/feature-7cd8-phase05-storage-settings-ui`

### Steps

Files under `src/Enigma.WorkTracker.Desktop/`.

1. Port `Services/StartupService.cs` and `Services/AppRestart.cs`; register them. In `App.axaml.cs`,
   replace the direct navigation to the Dashboard by the start-up sequence of Beacon: the store is
   initialized behind the overlay, then the app opens the Dashboard, or Settings with an error message
   when the storage cannot be used.
2. Port `ViewModels/Settings/StorageSettingsViewModel.cs` and
   `Views/Settings/StorageSettingsView.axaml(.cs)`; add `Storage` to `SettingsSections` and show the
   section after Appearance. Keep Beacon's flow: "In use: …", Test, the "Copy current data to the new
   storage" option, Apply, then the restart prompt. Changes against Beacon:
   - Provider list, in this order: `JSON files`, `SQLite`, `PostgreSQL`, `SQL Server`,
     `MySQL / MariaDB`.
   - `JSON files` shows the folder field with its Browse button, as Beacon.
   - Every database provider shows one "Connection string" text box, never pre-filled, with this
     watermark:
     | Provider | Watermark |
     |---|---|
     | SQLite | `Data Source=worktracker.db` |
     | PostgreSQL | `Host=localhost;Database=worktracker;Username=me;Password=…` |
     | SQL Server | `Server=localhost;Database=worktracker;Trusted_Connection=True;TrustServerCertificate=True` |
     | MySQL / MariaDB | `Server=localhost;Database=worktracker;User ID=me;Password=…` |
   - SQLite also shows a "Browse…" button: a save-file picker (`*.db`) whose result replaces the text
     box content by `Data Source=<chosen path>`.
   - Caption under the text box: "Leave empty to keep the saved connection string." when the selected
     provider is the one in use; "Leave empty to use worktracker.db in the application's data
     folder." when SQLite is selected and not in use; "The database must exist. WorkTracker creates
     its tables." for the three server engines.
   - Empty text box: provider in use → the saved connection string is kept; SQLite not in use → no
     connection string (the default applies); a server engine not in use → the message "Enter a
     connection string." and neither Test nor Apply runs.
   - Keep the warning shown when secrets are not encrypted on this system.

### Acceptance criteria

- `dotnet build`: 0 warnings (XAML warnings included), 0 errors. `dotnet test`: no failure.
- Launch check, in PowerShell from the repository root, on an empty home folder:
  ```powershell
  $env:ENIGMA_WORKTRACKER_HOME = Join-Path $env:TEMP ('worktracker-smoke-' + [guid]::NewGuid().ToString('N'))
  $app = Start-Process 'src\Enigma.WorkTracker.Desktop\bin\Debug\net10.0\Enigma.WorkTracker.Desktop.exe' -PassThru
  Start-Sleep -Seconds 8
  $app.HasExited          # expected: False
  Stop-Process -Id $app.Id
  ```
  The newest file in `$env:ENIGMA_WORKTRACKER_HOME\logs` holds no Error or Fatal entry.
- Second launch check with a broken storage: write
  `{"storage":{"provider":"PostgreSql","connectionString":"Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x;Timeout=2"}}`
  to `settings.json` in a fresh home folder, start the app the same way: the process is still running
  after 15 seconds (the app shows Settings instead of closing). Without a display, record both checks
  as not run.
- By inspection of `StorageSettingsViewModel.cs`: no property returns the saved connection string to
  the view.

## Out of scope

- Other engines (Oracle, DB2, ODBC). The dialect seam is the way to add one.
- Creating the database or its user on a server engine.
- Indexes, foreign keys, optimistic concurrency, change detection between several machines.
- Importing Beacon data; export and import files (Beacon's data exchange).
- Encrypting the JSON files or the SQLite file.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How to support "any standard database"? | Dapper plus one small dialect class per engine; SQLite, PostgreSQL, SQL Server and MySQL/MariaDB built in | The statements are already plain SQL; only types and `CREATE TABLE` differ | EF Core: a second data-access style, four provider packages, migrations per provider. ODBC or a provider name typed by the user: positional parameters, no portable DDL, drivers to install |
| One connection string per provider or one in all? | One protected `ConnectionString` | One field to explain and protect; switching provider means entering the new one anyway | A field per engine: five settings, four of them unused |
| SQLite: file path or connection string? | Connection string; Browse fills `Data Source=…`; blank means the default file | The draft asks for it; options such as `Password` or `Cache` become possible | Keeping a file path next to the connection string |
| Relative SQLite path | Resolved against the application's data folder | Predictable whatever the working directory | Relative to the process directory |
| How are tags stored in SQL? | A JSON array in one text column | Same on four engines; services filter in memory | A `task_tags` table: joins and a second write per task, for no query that needs it |
| Text column types | Bounded `VARCHAR`/`NVARCHAR` for short values, unbounded for markdown | SQL Server and MySQL cannot index or key unbounded text; lengths match the domain limits | `TEXT` everywhere (invalid as a key on two engines) |
| Dates in native date types? | Text in ISO form, as Beacon | Identical on every engine; no driver or time-zone conversion | `timestamp`/`datetime2`/`DATETIME`: four behaviours to test |
| Migration safety on MySQL | Idempotent `CREATE TABLE` on every engine | MySQL DDL is not transactional | Relying on the transaction, as Beacon does |
| Verify the server engines how? | Contract tests behind environment variables, plus statement tests that always run | No database server is part of the project's tooling | Containers started by the tests: new infrastructure the project lacks |
| Secondary indexes | None | A few thousand rows, loaded whole | Indexes on `topic_id`: more DDL to keep portable, no measurable gain |
| Storage unreachable at start | The app opens Settings with the error (Beacon's behaviour) | The user must be able to fix the connection string | Closing with an error dialog |
