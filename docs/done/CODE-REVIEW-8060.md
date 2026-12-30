# CODE-REVIEW-8060 — [Medium] Unexplained ! operators

## Summary

`src/` holds no `!` operator any more. The question's options are read through a pattern that rejects a
null entry, and a PDF path without a folder is reported instead of assumed impossible.

## Files/modules touched

- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-8060.md`;
  `src/Enigma.WorkTracker.Assistant/Tools/`: `AssistantFileToolService.cs`, `AssistantQuestion.cs`;
  `tests/Enigma.WorkTracker.Assistant.UnitTests/Tools/`: `AssistantQuestionTests.cs`

## Deviations & follow-ups

- Eight of the ten operators went with `CODE-REVIEW-E98F-PHASE01`.
- No test for a PDF path without a folder: such a path (a bare network share) exists on Windows only.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1107 total, 1026 passed, 81 skipped, 0 failed.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
