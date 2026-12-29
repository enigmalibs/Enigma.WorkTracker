# CODE-REVIEW-948A-PHASE02 — Forms and settings ViewModels

## Summary

The four editor forms (project, topic, task, follow-up) and five settings sections (appearance,
reminders, file access, sign-in, storage) have tests: validation, the draft they build, what is saved
and when, command enabling, confirmations and the error path. None needs a window or a dispatcher.

## Files/modules touched

- Created, under `tests/Enigma.WorkTracker.Desktop.UnitTests/`: `Fakes/RecordingFeedback.cs`,
  `Fakes/TestWorkspace.cs`, `Fakes/FakeStorageDialogs.cs`, and 8 test classes under `ViewModels/`
- Modified: `tests/Enigma.WorkTracker.Core.UnitTests/Fakes/FakeAppSettingsStore.cs` (counts saves, can
  fail), the Desktop test project file (three more linked fakes), `docs/roadmap.md`,
  `docs/plan/CODE-REVIEW-948A.md`

## Deviations & follow-ups

- The assistant section (`AssistantSettingsViewModel`) is not covered beyond its summary text: it posts
  to `Dispatcher.UIThread`. `CODE-REVIEW-AA03` removes that.
- "Restart now" after a storage change is not covered: it starts a process through a static.
  `CODE-REVIEW-E85A` injects it and tests it.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1074 total, 991 passed, 81 skipped, the baseline's 2
  failed. 50 tests added.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Fake or real services behind the forms? | The real Core services over the in-memory store | A draft is worth something only if the service accepts it | A mock per service |
