# CODE-REVIEW-0952 — [Low] Chat text rebuilt per delta

## Summary

The words of an answer are collected in a `StringBuilder` (`StreamedText`) and shown in the message every 200 ms at
most. The first words show at once, and the rest when the turn ends, fails or is stopped.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/ViewModels/Assistant/`: `StreamedText.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Assistant/`: `StreamedTextTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-0952.md`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Assistant/`: `AssistantPanelViewModel.cs`,
  `AssistantTurnRunner.cs`, `ChatMessageViewModel.cs`, `ChatTranscript.cs`;
  `src/Enigma.WorkTracker.Desktop/Views/Assistant/`: `AssistantPanelView.axaml`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Assistant/`: `AssistantPanelViewModelTests.cs`,
  `AssistantTurnRunnerTests.cs`; `tests/Enigma.WorkTracker.Desktop.UnitTests/Views/`: `LongListTests.cs`

## Deviations & follow-ups

- The timer factory comes with the transcript, not with the turn runner: the runner already takes four services.
  `ChatTranscript.Write` adds the answer and returns its text; the runner still decides when it ends.
- The markdown view read the growing text too, although hidden. It now gets it when the answer is complete.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1329 total, 1221 passed, 108 skipped, 0 failed.
- Tests: 1 000 words in one second update the message 7 times at most, and none is lost; a stop shows what was held
  back; nothing comes after a failure.
- All 52 off-screen renders are the same as before, one of them after it was drawn a second time.
- Not tried with a live Claude Code: the tests skip it here.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
