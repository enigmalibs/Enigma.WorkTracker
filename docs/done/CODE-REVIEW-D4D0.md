# CODE-REVIEW-D4D0 — [Medium] Integration tests among units

## Summary

The tests that need a database server, Claude Code or a browser moved to two projects of their own. The
unit projects skip nothing any more for want of something external; the variables and skip reasons are
unchanged, and the README gives the command that runs each group.

## Files/modules touched

- Created: `tests/Enigma.WorkTracker.Core.IntegrationTests/`, `tests/Enigma.WorkTracker.Assistant.IntegrationTests/`
- Moved there: `ServerStoreContractTests.cs` and its three engines, `LiveClaudeCliTests.cs`, and the two
  real prints of `HeadlessBrowserPdfConverterTests.cs` (now `LiveBrowserPdfTests.cs`)
- Modified: `Enigma.WorkTracker.slnx`, the Core and Assistant project files (`InternalsVisibleTo`),
  `README.md`, `docs/RELEASE.md`, `docs/roadmap.md`, `docs/plan/CODE-REVIEW-D4D0.md`

## Deviations & follow-ups

- Two skips are left in the unit projects on Linux: tests of Windows-only behaviour (DPAPI, Windows paths).
- Not run here: no database server, browser or Claude Code turn was available. The tests compile, are
  found, and report their skip reason.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1101 total as before, 1020 passed, 81 skipped (72
  and 7 of them in the new projects), 0 failed.
- `dotnet test --solution Enigma.WorkTracker.slnx` exits 0, and so does each new project alone with
  every test skipped.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Share the contract and the fakes how? | Linked as source from the unit projects | Same as the Desktop tests; one definition | A test library project |
