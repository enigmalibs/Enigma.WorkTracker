# FEATURE-7CD8-PHASE05 — Storage settings UI & startup

## Summary

The app now opens the storage behind the loading overlay when the main window opens, using the ported
`StartupService`. It then shows the Dashboard, or Settings with the error when the storage cannot be
used.

The Settings page gains a Storage section after Appearance, ported from Beacon:
- **Flow:** "In use: …", Test, the copy-data option, Apply, then the restart prompt.
- **Provider list:** JSON files, SQLite, PostgreSQL, SQL Server, MySQL / MariaDB.
- **JSON:** a folder field with Browse.
- **Databases:** one never-pre-filled "Connection string" box with the per-provider watermark. For
  SQLite, a Browse button writes `Data Source=<path>` into the box.
- **Caption and empty box:** a caption under the box says what an empty box means, and the empty-box
  rules apply as the plan specifies.
- **Unencrypted warning:** kept.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Desktop/Services/StartupService.cs`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/StorageSettingsViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/Views/Settings/StorageSettingsView.axaml(.cs)`

Modified:
- `src/Enigma.WorkTracker.Desktop/App.axaml.cs`
- `src/Enigma.WorkTracker.Desktop/Composition/ServiceCollectionExtensions.cs`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/SettingsSections.cs`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/SettingsPageViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/SettingsPageView.axaml`
- `docs/roadmap.md`, `docs/plan/FEATURE-7CD8.md` (FEATURE-7CD8 is now `DONE`)

## Deviations & follow-ups

- `AppRestart` was already ported in FEATURE-0F8A-PHASE03. It is a static class, so there is nothing to
  register.
- **"In use"** for the caption and the empty-box rule is the **saved** provider (`storage.Current`), as
  in Beacon's view model. After an Apply that waits for a restart, the saved connection string belongs to
  the newly saved provider. Comparing against the running provider could hand that string to the wrong
  engine. The "In use: …" line still describes the running storage.
- When a server engine is the saved provider, its caption is "Leave empty to keep the saved connection
  string." rather than "The database must exist…": the empty-box behaviour takes priority in the caption.
- "Enter a connection string." appears as an InfoBar warning (`IUserFeedback.Warning`), and neither Test
  nor Apply runs.
- The Desktop project has no test project, so the view model is verified by build, inspection and the
  launch checks, as the plan's acceptance criteria require.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where the watermark lives | On `StorageProviderOption` (`Watermark`), bound as `SelectedProvider.Watermark` | One list holds label and example; no converter |
| SQLite watermark source | `WorkTrackerStoreFactory.DefaultSqliteConnectionString` | Same value as the factory's default |
| Where the empty-box rule is enforced | `BuildCandidate` returns `null` for an empty server string not in use | One check serves Test and Apply |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- `dotnet build`: 0 warnings (XAML included), 0 errors.
- `dotnet test`: total 394, succeeded 325, failed 0, skipped 69 (the three server contract classes, as
  in PHASE03–04).
- **Launch check 1**, on an empty home folder:
  - `HasExited` after 8 s: `False`.
  - `worktracker-20261217.log` holds no `[ERR]`/`[FTL]` line.
  - The log shows the four JSON collections loaded, so the startup sequence opened the store.
- **Launch check 2**, with `settings.json` set to PostgreSQL at `127.0.0.1:1`:
  - `HasExited` after 15 s: `False`.
  - The log holds the expected `[ERR] Error shown to the user: Storage unavailable: … Failed to connect
    to 127.0.0.1:1. Check the Storage section of the settings.`
  - `Password=x` does not appear in the log.
  - The app stayed up and navigated to Settings.
- Both smoke homes were deleted afterwards.
- By inspection of `StorageSettingsViewModel.cs`, no property returns the saved connection string. The
  saved value is read only inside the private `BuildCandidate`. `ConnectionString` holds only what the
  user typed and is cleared after Apply.
