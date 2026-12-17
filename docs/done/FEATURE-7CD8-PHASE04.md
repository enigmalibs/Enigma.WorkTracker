# FEATURE-7CD8-PHASE04 — Storage settings & wiring

## Summary

Ported the storage plumbing onto the single protected `ConnectionString`:
- `SecretProtectors.cs`: unchanged.
- `WorkTrackerStoreFactory`: JSON, or `SqlDialects.For(provider)` plus
  `PrepareConnectionString(…, data folder)` for every database. A blank SQLite string means
  `Data Source=worktracker.db`; a blank server string is a `StorageException`.
- `UnavailableWorkTrackerStore`: the four repositories, including the cascade deletes.
- `StorageTransferService`: copies projects, topics, tasks, then follow-ups, into an empty target.
- `StorageSwitchService`: `Clean` keeps only the chosen provider's own setting.

`AddWorkTrackerCore` now registers the whole Core as singletons: protector, factory, transfer, switch,
the store with its unavailable fallback, `DataWriteLock`, the notifier, and the six services.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Core/Settings/SecretProtectors.cs`
- `src/Enigma.WorkTracker.Core/Storage/WorkTrackerStoreFactory.cs`, `UnavailableWorkTrackerStore.cs`,
  `StorageTransferService.cs`, `StorageSwitchService.cs`
- `tests/…/Settings/SecretProtectorTests.cs`
- `tests/…/Storage/WorkTrackerStoreFactoryTests.cs`, `StorageSwitchServiceTests.cs`,
  `StorageTransferServiceTests.cs`, `UnavailableWorkTrackerStoreTests.cs`
- `tests/…/ServiceCollectionExtensionsTests.cs`

Modified:
- `src/Enigma.WorkTracker.Core/ServiceCollectionExtensions.cs`
- `Directory.Packages.props`
- `tests/…/Enigma.WorkTracker.Core.UnitTests.csproj`
- `docs/roadmap.md`, `docs/plan/FEATURE-7CD8.md`

## Deviations & follow-ups

- **Test-only packages.** The test project now references `Microsoft.Extensions.DependencyInjection`
  and `Microsoft.Extensions.Logging` (10.0.16, the version family the solution already uses). The plan's
  DI test needs `new ServiceCollection().AddLogging()`, which the abstractions alone do not provide. Both
  are MIT.
- **"Empty keeps the saved connection string."** Beacon implements this rule in
  `StorageSettingsViewModel`, not in `StorageSwitchService`, so per the plan it moves with the view model
  in PHASE05. Here `Clean` only trims, and drops the setting the chosen provider does not use.
- `IWorkTrackerStore` registrations are `IAsyncDisposable` only, as in Beacon. A host must dispose the
  container asynchronously; the DI tests use `await using`.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| `Describe` of an unsupported provider value | The enum name, as Beacon's `default` branch | Never throws from a display method |
| Where the blank-SQLite default lives | `WorkTrackerStoreFactory.DefaultSqliteConnectionString` (public const) | PHASE05's caption and the factory then share one value |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- `dotnet build`: 0 warnings, 0 errors.
- `dotnet test`: total 394, succeeded 325, failed 0, skipped 69. The skips are only the three server
  contract classes from PHASE03. The Windows-only DPAPI tests ran on this Windows machine.
- Proof that a description never contains the password:
  `WorkTrackerStoreFactoryTests.Describe_OfAServerTarget_NeverContainsThePassword` covers SQL Server and
  MySQL.
- By inspection, `WorkTrackerStoreFactory` names no dialect or provider type. It reaches every database
  through `SqlDialects.For`; its only SQLite mention is the `StorageProviderKind.Sqlite` default for a
  blank string.
- New tests:
  - **Factory:**
    - a SQL store, with the right dialect, for each of the four database providers; the hosts do not
      resolve, which proves `Create` opens no connection;
    - a blank SQLite string resolves to `<data folder>/worktracker.db`;
    - a relative `Data Source` resolves against the data folder;
    - a blank string throws for the three server engines;
    - `ProtectSecrets` protects a SQLite connection string.
  - **Transfer:** JSON → SQLite → JSON of a project with two topics, tags and the three precisions; a
    non-empty target is refused for each of the four collections.
  - **Unavailable store:** the cascade deletes fail.
  - **DI:** the container builds with `ValidateOnBuild` and resolves every service; services are
    singletons; unusable settings resolve an `UnavailableWorkTrackerStore`.
