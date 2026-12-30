# CODE-REVIEW-2661 — [Medium] Assistant panel class too big

## Summary

Running a turn is `AssistantTurnRunner`: it sends the message and writes what Claude Code reports into the
chat, up to a stop or a failure. The chat itself — messages, open questions, what the last turn reported —
is `ChatTranscript`, and the panel's words are in `Presentation/AssistantText`. The panel's ViewModel keeps
its state and its commands: 460 lines became about 300, none of them about events.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/Presentation/`: `AssistantText.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Assistant/`: `AssistantTurnRunner.cs`, `AssistantUsage.cs`,
  `ChatTranscript.cs`; `tests/Enigma.WorkTracker.Desktop.UnitTests/Fakes/`: `ScriptedConversation.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Assistant/`: `AssistantPanelViewModelTests.cs`,
  `AssistantTurnRunnerTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-2661.md`;
  `src/Enigma.WorkTracker.Desktop/Composition/`: `ServiceCollectionExtensions.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Assistant/`: `AssistantPanelViewModel.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Assistant/AssistantPanelTextTests.cs ->
  tests/Enigma.WorkTracker.Desktop.UnitTests/Presentation/`: `AssistantTextTests.cs`

## Deviations & follow-ups

- `ChatTranscript` and `AssistantUsage` were not in the plan: the runner needs somewhere to write that is
  not the panel.
- Two checks for an answer already taken out of the chat are gone. A new conversation waits for the running
  turn before it clears the messages, so the answer is always there.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1209 total, 1128 passed, 81 skipped, 0 failed.
- `AssistantTurnRunnerTests`: text, tools, question, refused key, stop, failure, account, missing tools and
  usage limits, over a scripted conversation.
- `AssistantPanelViewModelTests`: suggestion, running turn, answer to a question, new conversation, change
  of account.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
