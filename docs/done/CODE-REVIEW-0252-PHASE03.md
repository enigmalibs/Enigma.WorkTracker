# CODE-REVIEW-0252-PHASE03 — [Medium] One editor-page base

## Summary

The task and follow-up editor pages share one generic base, `EditorPageViewModel<TForm, TItem>`: loading,
save, delete, the question about unsaved changes and the error handling. Each page keeps its service calls.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/ViewModels/`: `IEditorForm.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/`: `EditorPageViewModel.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/ViewModels/Pages/`: `EditorPageTests.cs`,
  `FollowUpEditorPageViewModelTests.cs`, `TaskEditorPageViewModelTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-0252.md`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/FollowUps/`: `FollowUpEditorViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/`: `FollowUpEditorPageViewModel.cs`,
  `TaskEditorPageViewModel.cs`; `src/Enigma.WorkTracker.Desktop/ViewModels/Tasks/`: `TaskEditorViewModel.cs`

## Deviations & follow-ups

- The texts are built from the item's noun; they are the same as before.
- The two forms implement `IEditorForm`, so that the base can tell an edit from a refusal or a validity
  change.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1142 total, 1061 passed, 81 skipped, 0 failed.
- Added `EditorPageTests`, run on both pages over the real services: create, update, a missing item, the
  question about unsaved changes, a refused save, a save and a delete that fail, a confirmed delete. A task
  opened from the Dashboard returns there.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How are the two requests given to the base? | Each page unpacks its own | The navigator's interface stays as it is | One request type for both, with an origin the follow-up never uses |
