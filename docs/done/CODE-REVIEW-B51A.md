# CODE-REVIEW-B51A — [Medium] Length limits written 3 times

## Summary

The field limits are public constants in one Core class. The services, the import, the forms' validation
and messages, and the text boxes read them there, so a changed limit changes everywhere at once.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Core/Domain/`: `DomainLimits.cs`;
  `tests/Enigma.WorkTracker.Assistant.UnitTests/Mcp/`: `ToolDescriptionTests.cs`;
  `tests/Enigma.WorkTracker.Core.UnitTests/Domain/`: `DomainLimitsTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-B51A.md`;
  `src/Enigma.WorkTracker.Core/Exchange/`: `ExchangeValidator.cs`; `src/Enigma.WorkTracker.Core/Services/`:
  `DomainRules.cs`, `FollowUpService.cs`, `ProjectService.cs`, `TaskService.cs`, `TopicService.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/FollowUps/`: `FollowUpEditorViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/`: `NamedEditorViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Tasks/`: `TaskEditorViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/Views/Pages/`: `FollowUpEditorPageView.axaml`, `TaskEditorPageView.axaml`;
  `src/Enigma.WorkTracker.Desktop/Views/Projects/`: `ProjectEditorView.axaml`, `TopicEditorView.axaml`

## Deviations & follow-ups

- A large limit in a message is grouped as the user's culture does ("20,000" or "20 000"), where the
  literal text always had a space.
- Added beyond the plan: a test that the limits stated in the assistant's tool descriptions are the real
  ones. An attribute's text cannot be built from a number, so those literals stay.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1114 total, 1033 passed, 81 skipped, 0 failed.
- A limit raised beyond its database column fails `DomainLimitsTests`, whose comment says a migration is
  needed.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Should the schema read the limits too? | No, a test compares them | The widths are those existing databases were created with | Constants in `SqlSchema`, which would hide the need for a migration |
