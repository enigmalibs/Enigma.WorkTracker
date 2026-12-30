# CODE-REVIEW-0252-PHASE02 — [Medium] One form-dialog helper

## Summary

One service, `IFormDialogService`, shows a form in the window's dialog until it is accepted or dismissed.
The project and topic forms and the import and export trees use it; their two copies of the loop are gone.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/Services/`: `FormDialogService.cs`, `IDialogForm.cs`,
  `IFormDialogService.cs`; `tests/Enigma.WorkTracker.Desktop.UnitTests/Services/`:
  `FormDialogServiceTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-0252.md`;
  `src/Enigma.WorkTracker.Desktop/Composition/`: `ServiceCollectionExtensions.cs`;
  `src/Enigma.WorkTracker.Desktop/Services/`: `WorkspaceEditor.cs`, `WorkspaceExchanger.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Exchange/`: `ExchangeDialogViewModel.cs`;
  `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/`: `NamedEditorViewModel.cs`

## Deviations & follow-ups

- When a service refuses a project or topic for several reasons, each is on its own line, as the import
  already did; they were joined with a space. The form lets only one through in practice.
- An export refused by the validation still ends with an error message instead of coming back: the form
  cannot correct the stored data.
- The views are still made by the services: `CODE-REVIEW-AA03` moves that to a factory.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1127 total, 1046 passed, 81 skipped, 0 failed.
- Added `FormDialogServiceTests` over the window's real dialog: a refused form comes back with its values
  and the reasons; an attempt that is not done shows it again; the primary button follows the form; any
  other failure goes to the caller.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How does the dialog know the form? | A small interface, `IDialogForm`: can submit, error | The two forms share no base class and name their state differently | Passing the property name and two delegates |
