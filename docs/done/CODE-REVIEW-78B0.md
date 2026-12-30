# CODE-REVIEW-78B0 — [Low] Two misleading security texts

## Summary

The SQL Server example no longer switches the check of the server's certificate off. A note under the box, shown
for SQL Server only, says when a test server on the own computer needs `TrustServerCertificate=True` and what it
does. The confirmation for unlimited file access says "your account".

## Files/modules touched

- Modified: `README.md`; `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-78B0.md`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/`: `AssistantFileAccessSettingsViewModel.cs`,
  `StorageSettingsViewModel.cs`; `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Settings/`:
  `AssistantFileAccessSettingsViewModelTests.cs`, `StorageSettingsViewModelTests.cs`

## Deviations & follow-ups

- Documentation: the README's example and a line under its table follow the application.
- The two messages about a secret encrypted by Windows still name it: they are only shown where it is true.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1305 total, 1197 passed, 108 skipped, 0 failed.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
