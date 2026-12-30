# CODE-REVIEW-AA03-PHASE02 — [Medium] Icons, file types and dialog views

## Summary

The ViewModels expose an icon's name, and a converter in the views gives its geometry. File and folder
pickers sit behind `IPathPicker`, and the dialogs' views come from one factory keyed by ViewModel.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/Presentation/`: `IconGeometryConverter.cs`;
  `src/Enigma.WorkTracker.Desktop/Services/`: `DialogViewFactory.cs`, `IDialogViewFactory.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Fakes/`: `FakeFormDialog.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Presentation/`: `IconGeometryConverterTests.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Services/`: `WorkspaceExchangerTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-AA03.md`; `src/Enigma.WorkTracker.Desktop/`:
  `App.axaml`; `src/Enigma.WorkTracker.Desktop/Composition/`: `ServiceCollectionExtensions.cs`;
  `src/Enigma.WorkTracker.Desktop/Presentation/`: `KindIcons.cs`;
  `src/Enigma.WorkTracker.Desktop/Services/`: `AboutDialogService.cs`, `FormDialogService.cs`,
  `IFormDialogService.cs`, `IPathPicker.cs`, `PathPicker.cs`, `WorkspaceEditor.cs`, `WorkspaceExchanger.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/FollowUps/`: `FollowUpCardViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/`: `AssistantSettingsViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Tasks/`: `TaskRowViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/Views/Pages/`: `TopicPageView.axaml`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Fakes/`: `FakePathPicker.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Services/`: `FormDialogServiceTests.cs`

## Deviations & follow-ups

- `KindIcons.GeometryOf`, made read-only by `CODE-REVIEW-E85A`, is gone; the converter caches instead.
- `UserFeedback` still builds the text of a confirmation and the busy card: it is the adapter of those
  hosts, and neither is a view of a ViewModel.
- The navigation's icons and pages stay in `PageNavigator`: `CODE-REVIEW-959F` looks at that class.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1163 total, 1082 passed, 81 skipped, 0 failed.
- Added `WorkspaceExchangerTests` (export, a cancelled picker, refusals, an import over existing items, one
  that stops half-way) and `IconGeometryConverterTests`. `ViewLoadTests` still opens every dialog.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Data templates or a factory for the dialog views? | A factory | A dialog shown again after a refusal keeps the same view, with what was expanded or scrolled | Data templates in `App.axaml`, which make a new view each time |
