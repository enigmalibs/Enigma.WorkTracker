# FEATURE-0F8A-PHASE02 — App paths & settings store

## Summary

Ported the application paths and the settings store from Enigma.Beacon and defined the complete
`settings.json` model in one go: theme, storage (five providers, one protected connection string),
reminder thresholds and assistant settings (no super-user switch). `AddWorkTrackerCore` registers
only the paths, the settings store and the clock; FEATURE-7CD8 PHASE04 adds the rest.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Core/AppPaths.cs`
- `src/Enigma.WorkTracker.Core/ServiceCollectionExtensions.cs`
- `src/Enigma.WorkTracker.Core/Settings/AppSettings.cs`, `StorageSettings.cs`, `ReminderSettings.cs`,
  `AssistantFileAccess.cs`, `AssistantSettings.cs`, `IAppSettingsStore.cs`, `JsonAppSettingsStore.cs`
- `tests/Enigma.WorkTracker.Core.UnitTests/AppPathsTests.cs`
- `tests/Enigma.WorkTracker.Core.UnitTests/Settings/JsonAppSettingsStoreTests.cs`
- `tests/Enigma.WorkTracker.Core.UnitTests/Fakes/FakeAppSettingsStore.cs`, `FixedTimeProvider.cs`

Deleted: `tests/Enigma.WorkTracker.Core.UnitTests/SmokeTests.cs`.

Modified: `docs/roadmap.md`, `docs/plan/FEATURE-0F8A.md` (status).

## Deviations & follow-ups

- `StorageSettings.ConnectionString` names `ISecretProtector` in `<c>` rather than `<see cref>`: the
  type arrives with FEATURE-7CD8 PHASE04. That phase may turn it into a `cref`.
- The two Beacon super-user tests of `JsonAppSettingsStoreTests` were removed with the setting. The
  file-access test no longer writes `superUserMode` in its JSON.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How to cover `CreateDefault` and the override | Two tests: variable set → that folder; variable cleared → `%APPDATA%\Enigma.WorkTracker`. Both restore the previous value | The acceptance criterion asks for the first; the second pins the default folder name |
| Unnamed new test for the SQL Server settings | `StorageSettings_WithSqlServerAndAConnectionString_RoundTrip`, also checks the enum is written as a string | Matches the file's naming style |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- `dotnet build`: 0 warnings, 0 errors.
- `dotnet test`: total 18, succeeded 18, failed 0, skipped 0.
- Tests added: `AppPathsTests.CreateDefault_UsesTheHomeEnvironmentVariable_WhenItIsSet`,
  `AppPathsTests.CreateDefault_UsesTheApplicationDataFolder_WhenTheVariableIsNotSet`,
  `JsonAppSettingsStoreTests.StorageSettings_WithSqlServerAndAConnectionString_RoundTrip`, plus the
  ported Beacon cases.
- Search for `SuperUserMode`, `SqliteFilePath`, `PostgreSqlConnectionString`, `RecentMeetingDays` in
  `src/` and `tests/`: no match. Search for "Beacon": no match.
