# CODE-REVIEW-948A-PHASE01 — Test project and the pure functions

## Summary

`tests/Enigma.WorkTracker.Desktop.UnitTests` exists, runs with the solution, and covers the Desktop
project's functions that need no window: the drag arithmetic, the topic page's split, the assistant
panel's and the settings card's texts, and the presentation helpers.

## Files/modules touched

- Created: `tests/Enigma.WorkTracker.Desktop.UnitTests/` (project file and 9 test classes)
- Modified: `Enigma.WorkTracker.slnx`, `src/Enigma.WorkTracker.Desktop/Enigma.WorkTracker.Desktop.csproj`
  (`InternalsVisibleTo`), `README.md` (project table), `docs/roadmap.md`, `docs/plan/CODE-REVIEW-948A.md`

## Deviations & follow-ups

- One test goes beyond the list: every tool of the MCP server must have a label in `ToolActivityText`,
  or the chat would show its raw name. All have one.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1024 total, 941 passed, 81 skipped, the baseline's 2
  failed. 78 tests added.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Entities for the tests | The Core tests' `Entities.cs`, linked | One definition | A copy |
