# CODE-REVIEW-E85A — [Medium] Statics with state or process

## Summary

Restarting the application is a registered service, so the storage switch can be tested without
restarting the test host. The table of kind icons is made once and never changed afterwards.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/Services/`: `AppRestarter.cs`, `IAppRestarter.cs`,
  `IPathPicker.cs`, `PathPicker.cs`; `tests/Enigma.WorkTracker.Desktop.UnitTests/Fakes/`:
  `FakePathPicker.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-E85A.md`; `src/Enigma.WorkTracker.Desktop/`:
  `Program.cs`; `src/Enigma.WorkTracker.Desktop/Composition/`: `ServiceCollectionExtensions.cs`;
  `src/Enigma.WorkTracker.Desktop/Presentation/`: `KindIcons.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/`: `StorageSettingsViewModel.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Settings/`: `StorageSettingsViewModelTests.cs`
- Deleted: `src/Enigma.WorkTracker.Desktop/Services/`: `AppRestart.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Fakes/`: `FakeStorageDialogs.cs`

## Deviations & follow-ups

- Added beyond the plan: `IPathPicker`, which asks for the data folder and the SQLite file. The restart
  service would have been the fifth dependency of `StorageSettingsViewModel`; the picker replaces two.
  `CODE-REVIEW-AA03` moves the other pickers behind it.
- The handle of the process started by a restart is released now.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1117 total, 1036 passed, 81 skipped, 0 failed.
- Added: the switch restarts once after an accepted confirmation, never after a refused one or a failure;
  a restart that fails is shown; the pickers fill the form.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| When is the icon table made? | At the first use of a geometry | Parsing one needs the rendering platform, which plain unit tests do not start | A static initializer, which would break `IconOf` in those tests |
