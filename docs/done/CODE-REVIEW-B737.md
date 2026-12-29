# CODE-REVIEW-B737 — [Medium] Locator tests red on Linux

## Summary

The locator tests build the file names they register the way the locator does, so they pass on every
system. The suite has no failing test left on Linux.

## Files/modules touched

- Modified: `tests/Enigma.WorkTracker.Assistant.UnitTests/Cli/ClaudeCliLocatorTests.cs`,
  `docs/roadmap.md`, `docs/plan/CODE-REVIEW-B737.md`

## Deviations & follow-ups

- `ConfiguredPath_Wins_WhenTheFileExists` had the same mistake without failing: the file that must lose
  was never found on Linux. Corrected too.
- `BrowserLocatorTests` already combines its paths: unchanged.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`; its 2 failures are the ones fixed here.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1101 total, 1020 passed, 81 skipped, 0 failed.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
