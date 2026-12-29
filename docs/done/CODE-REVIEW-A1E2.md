# CODE-REVIEW-A1E2 — [Medium] Unreadable settings stop start

## Summary

A settings file that cannot be read, or an invalid one that cannot be renamed, no longer ends the process at
the start. The defaults are used, the failure is logged once with its cause, and the window tells the user.
Until the next start every save is refused, so the user's file is never replaced by the defaults.

## Files/modules touched

- Created: `tests/Enigma.WorkTracker.Core.UnitTests/Fakes/`: `RecordingLogger.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Services/`: `StartupServiceTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-A1E2.md`;
  `src/Enigma.WorkTracker.Core/Settings/`: `IAppSettingsStore.cs`, `JsonAppSettingsStore.cs`;
  `src/Enigma.WorkTracker.Core/Storage/`: `StorageSwitchService.cs`;
  `src/Enigma.WorkTracker.Desktop/Services/`: `StartupService.cs`;
  `tests/Enigma.WorkTracker.Assistant.UnitTests/Fakes/`: `FakeAppSettingsStore.cs`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Fakes/`: `FakeAppSettingsStore.cs`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Settings/`: `JsonAppSettingsStoreTests.cs`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Storage/`: `StorageSwitchServiceTests.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/`: `Enigma.WorkTracker.Desktop.UnitTests.csproj`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Services/`: `UserFeedbackTests.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Pages/`: `PageReloaderFactoryTests.cs`,
  `PageReloaderTests.cs`, `ProjectsPageViewModelTests.cs`
- Deleted: `tests/Enigma.WorkTracker.Desktop.UnitTests/Fakes/`: `RecordingLogger.cs`

## Deviations & follow-ups

- `IAppSettingsStore` gained `EnsureWritable` besides `LoadFailure`: a storage switch calls it first, or it
  would copy the data into a new storage and only then fail to record it.
- The message shown also leaves the warning line `UserFeedback` writes for every error it shows. The failure
  itself, with its exception, is logged once.
- The warning about a renamed file is now written after the rename, not before it.
- `RecordingLogger` moved to the Core tests' fakes, linked into the Desktop tests like the others.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1217 total, 1136 passed, 81 skipped, 0 failed.
- New tests: a locked file, an invalid file in a read-only folder (not on Windows), the refused save with the
  file unchanged, a normal load and save afterwards, the untouched target of a storage switch, the message.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| What does the user see when the storage fails to open too? | The settings message, last | It is the cause to fix first, and a later message covers an earlier one | One combined message |
