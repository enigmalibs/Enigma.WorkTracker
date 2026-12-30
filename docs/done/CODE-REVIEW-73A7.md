# CODE-REVIEW-73A7 — [Low] System clock read directly

## Summary

The name of a set-aside settings file and the name offered for an export come from the injected
`TimeProvider`, in local time as before. No `DateTime.Now`, `DateTime.Today` or `DateTimeOffset.Now` is left
in `src/`.

## Files/modules touched

- Created: `tests/Enigma.WorkTracker.Desktop.UnitTests/Services/`: `PathPickerTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-73A7.md`;
  `src/Enigma.WorkTracker.Core/Settings/`: `JsonAppSettingsStore.cs`;
  `src/Enigma.WorkTracker.Desktop/Services/`: `IPathPicker.cs`, `PathPicker.cs`, `WorkspaceExchanger.cs`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Settings/`: `JsonAppSettingsStoreTests.cs`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Storage/`: `StorageSwitchServiceTests.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Fakes/`: `FakePathPicker.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Services/`: `WorkspaceExchangerTests.cs`

## Deviations & follow-ups

- The export's name moved from `WorkspaceExchanger` to `PathPicker`, which already names the SQLite file: a
  fifth constructor parameter would have broken the limit SOLID-01 has just restored.
- `Stopwatch` stays in the Claude Code client: it measures how long a turn takes, it does not read a date.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1277 total, 1169 passed, 108 skipped, 0 failed.
- `PathPickerTests` and `JsonAppSettingsStoreTests` pin both names at a time where the local date and the UTC
  date differ.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
