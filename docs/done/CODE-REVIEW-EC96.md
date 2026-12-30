# CODE-REVIEW-EC96 — [High] No last-resort error handler

## Summary

An exception nobody caught is now logged as `[FTL]` with its stack trace, whichever way it surfaces: the
UI thread, a task nobody awaited, or the process itself. Once the window is up, an exception on the UI
thread shows a message and the application goes on, so a form being edited is not lost. A failed start and
an unreliable process (out of memory, access violation) still end it.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/Services/UnhandledExceptionHandler.cs`,
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Services/UnhandledExceptionHandlerTests.cs`,
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Fakes/RecordingLogger.cs`
- Modified: `src/Enigma.WorkTracker.Desktop/App.axaml.cs`,
  `src/Enigma.WorkTracker.Desktop/Composition/ServiceCollectionExtensions.cs`, `docs/roadmap.md`,
  `docs/plan/CODE-REVIEW-EC96.md`

## Deviations & follow-ups

- An exception before the container exists (reading the configuration, creating the home folder) is still
  not logged: the log is part of that container.
- No explicit flush in the process-level handler: the file sink writes at each entry.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1094 total, 1011 passed, 81 skipped, the baseline's
  2 failed. 6 tests added; one lets a real command throw in the headless window.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| What is a burst? | One message per 10 seconds, every failure logged | The message is the same sentence each time | Comparing stack traces |
| Pass the exception to `IUserFeedback.Error`? | No | It would be logged a second time | Passing it |
