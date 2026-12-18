# FEATURE-1AE3-PHASE05 — Export button and dialog

## Summary

The Projects page gains an "Export" button between "New project" and Refresh, disabled while there is
no project. It opens a dialog titled "Export" listing every project (archived ones suffixed
"(archived)"), expanded to its topics; a topic unfolds to its `Tasks` and `Timeline` groups. Each row
has a check box, an icon, its label, a caption (counts, status or date) and an "Update" chip for items
that already exist (unused by export, shown by PHASE06's import). Everything is checked at first; the
PHASE04 rules cascade the checks, the summary above the tree counts the selection, "Select all" and
"Select none" reset it, and "Export" is disabled while nothing is selected. Arrows move in the tree and
Space toggles the selected row. "Export" asks for a file (`enigma-work-tracker-<date>.json` proposed,
type "Enigma Work Tracker export (*.json)"), writes the selection and shows a success bar naming the
counts and the file; cancelling the picker shows the dialog again with the same selection. A failed
export shows "The export failed: …".

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/Presentation/ExchangeText.cs`
- Created: `src/Enigma.WorkTracker.Desktop/ViewModels/Exchange/ExchangeNodeViewModel.cs`,
  `ExchangeDialogViewModel.cs`
- Created: `src/Enigma.WorkTracker.Desktop/Views/Exchange/ExchangeDialogView.axaml`, `.axaml.cs`
- Created: `src/Enigma.WorkTracker.Desktop/Services/IWorkspaceExchanger.cs`, `WorkspaceExchanger.cs`,
  `ProjectsPageActions.cs`
- Modified: `src/Enigma.WorkTracker.Desktop/Composition/ServiceCollectionExtensions.cs`,
  `ViewModels/Pages/ProjectsPageViewModel.cs`, `Views/Pages/ProjectsPageView.axaml`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-1AE3.md`

## Deviations & follow-ups

- The page's Export button carries `AutomationProperties.Name="Export"` and each `TreeViewItem` its
  label: without them UI Automation named the button "Avalonia.Controls.StackPanel" and the rows
  nothing. "New project" and the other icon-and-text buttons of the app have the same gap — a
  follow-up, not fixed here.
- Enter inside the tree toggles the selected row's expansion (Avalonia's `TreeViewItem` handles it), so
  it does not reach the dialog's default button; Tab reaches "Export". Left as is: it is the standard
  tree behaviour.
- `ExportCommand` calls `IWorkspaceExchanger.ExportAsync` directly instead of a private `OnExportAsync`.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Date of the proposed file name | `DateTime.Today` | `TimeProvider` would be `WorkspaceExchanger`'s fifth dependency (house limit four); the Desktop project has no tests that would substitute it |
| Wording of a count | `ExchangeText.Count(n, noun)`, plural with "s" | The four nouns (project, topic, task, follow-up) all take "s" |
| Caption of a topic with no item | "Empty" | A blank caption reads as missing data |
| Groups in the view model | `ExchangeNode.IsGroup` picks the "Tasks" / "Timeline" label and icon | The node kind already tells them apart; no second flag |

## Build/test evidence

- Baseline: the run's, recorded in `docs/done/FEATURE-1AE3-PHASE01.md` (clean: 0 warnings, 0 failures).
- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings / 0 errors, no `AVLN` warning.
- `dotnet test --solution Enigma.WorkTracker.slnx`: 837 total, 761 passed, 76 skipped, 0 failed (first
  run, no fix cycle; run again after the automation names, same counts). No test added: the Desktop
  project has no test project; the logic underneath is PHASE02–PHASE04's, tested there.
- The application, run with a temporary `ENIGMA_WORKTRACKER_HOME` (2 projects, one archived; 3 topics;
  4 tasks; 2 follow-ups) and driven with UI Automation:
  - header: Show archived, New project, Export, Refresh; Export disabled on an empty home;
  - dialog "Export": ERP and Legacy (archived) expanded to Migration, Training (archived), Archive;
    every box checked; "Selected: 2 projects, 3 topics, 4 tasks and 2 follow-ups"; Export the accent
    default button (screenshot);
  - Right arrow unfolds Migration to Tasks / Timeline; Space on a task unchecks it and puts a dash on
    Tasks, Migration and ERP; a click on ERP's dash unchecks the whole project; checking a task under
    it checks Tasks, Migration and ERP (dash) and nothing else; "Select none" → "Selected: nothing",
    Export disabled; "Select all" restores everything;
  - the picker is titled "Export to", proposes `enigma-work-tracker-2026-12-18.json`; Escape shows
    the dialog again with the same selection; saving writes exactly the selection (2 projects, 2
    topics, 2 tasks; then everything: 2 / 3 / 4 / 2 with the tag "été" intact; then Legacy only:
    1 / 1 / 1), no `.tmp` left; success bar "Exported 1 project, 1 topic and 1 task to
    export-legacy.json." (screenshot);
  - error path: a first seed whose tag was mangled by the seeding script made the export refuse with
    the bar "The export failed: Task "Write the report": its tags are not valid." (one `[ERR]` line,
    the error shown to the user); with the corrected seed, no `[ERR]`, `[FTL]` or `[WRN]` line in
    either home's log.
- Documentation sweep: no section made wrong (README describes the feature in PHASE06).
