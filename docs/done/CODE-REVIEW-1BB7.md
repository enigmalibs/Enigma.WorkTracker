# CODE-REVIEW-1BB7 — [Low] Start log lacks configuration

## Summary

Right after the settings are loaded, the log gets one line: version and build, home folder, storage provider,
the assistant's file access and its sign-in.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/Composition/`: `StartupLog.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Composition/`: `StartupLogTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-1BB7.md`; `src/Enigma.WorkTracker.Desktop/`:
  `App.axaml.cs`

## Deviations & follow-ups

- It is written before the host starts, so a start that fails has it. "Enigma.WorkTracker started." still
  follows.
- The home folder may hold the user's account name; the finding asks for it, and the log is in that folder.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1286 total, 1178 passed, 108 skipped, 0 failed.
- `StartupLogTests`: the values are there; the server, the database's name, the password and the key are not.
- The call in `App` was compiled, not run: this machine has no display.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
