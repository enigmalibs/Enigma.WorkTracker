# CODE-REVIEW-C717-PHASE03 — [Low] Split the Desktop files

## Summary

Each file of the Desktop holds one top-level type and has its name.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/Navigation/`: `EditorOrigin.cs`, `FollowUpEditorRequest.cs`,
  `TaskEditorRequest.cs`; `src/Enigma.WorkTracker.Desktop/ViewModels/Assistant/`: `ChatRole.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/FollowUps/`: `FollowUpCardActions.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/`: `StorageProviderOption.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Tasks/`: `TaskRowActions.cs`;
  `src/Enigma.WorkTracker.Desktop/Views/Pages/`: `TopicSplit.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-C717.md`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Assistant/`: `ChatMessageViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/FollowUps/`: `FollowUpCardViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/`: `StorageSettingsViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Tasks/`: `TaskRowViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/Views/Pages/`: `TopicPageView.axaml.cs`
- Deleted: `src/Enigma.WorkTracker.Desktop/Navigation/`: `EditorRequests.cs`

## Deviations & follow-ups

- `Navigation/EditorRequests.cs`, whose name was no type's, is gone.
- The finding counted 47 files. Four of them are the exceptions; earlier items of this run had split a few others.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1329 total, 1221 passed, 108 skipped, 0 failed.
- A search over `src/` finds several top-level types in the four exceptions only, and no file named otherwise than
  its type.
- The lines of code are the same before and after, `using` and `namespace` lines aside.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
