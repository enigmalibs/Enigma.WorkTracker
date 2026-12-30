# CODE-REVIEW-9733 — [Low] Blocking test constructors

## Summary

The reminder, task and follow-up service tests implement `IAsyncLifetime`: the two inserts moved from the
constructor to `InitializeAsync`, with the test's token.

## Files/modules touched

- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-9733.md`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Reminders/`: `ReminderServiceTests.cs`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Services/`: `FollowUpServiceTests.cs`, `TaskServiceTests.cs`

## Deviations & follow-ups

None. A search of the test projects found no other call that blocks on a task.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1304 total, 1196 passed, 108 skipped, 0 failed.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
