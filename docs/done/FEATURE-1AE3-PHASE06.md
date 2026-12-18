# FEATURE-1AE3-PHASE06 — Import button, dialog and confirmation

## Summary

The Projects page gains "Import" between "New project" and "Export", always enabled. It asks for a file
("Import from", the export file type or any file), reads it, and shows the PHASE05 dialog titled "Import"
with the file's content: items whose id is already stored carry an "Update" chip, and the summary says
how many will be updated. When the selection holds stored items, a confirmation "Update existing items"
gives their counts; "Cancel" returns to the tree with the selection kept. The import runs behind a
"Importing…" card over the whole window (`IUserFeedback.RunBusyAsync`, over the window's overlay, with
the startup `LoadingCard` now taking a message), then a success bar gives the created and updated counts
and the page reloads. A refused import (a name already used) reopens the dialog with the reason above
the tree; a file that is not an export, or a newer format, shows an error bar; a storage failure half-way
says to import the file again. The README gains an *Import and export* section.

## Files/modules touched

- Modified: `src/Enigma.WorkTracker.Desktop/Views/LoadingCard.axaml`, `LoadingCard.axaml.cs`
- Modified: `src/Enigma.WorkTracker.Desktop/Services/IUserFeedback.cs`, `UserFeedback.cs`,
  `IWorkspaceExchanger.cs`, `WorkspaceExchanger.cs`
- Modified: `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/ProjectsPageViewModel.cs`,
  `Views/Pages/ProjectsPageView.axaml`
- Modified: `README.md`, `docs/roadmap.md`, `docs/plan/FEATURE-1AE3.md`

## Deviations & follow-ups

- A refusal's errors go above the tree one per line (`DomainValidationException.Errors` joined with new
  lines) rather than as the exception's message, which joins them with spaces.
- A refused file is logged at `Error` with its exception, as `feedback.Error` does for every error bar:
  the plan's call. A user's wrong pick could be a warning instead — a follow-up if the log gets noisy.
- An error bar stays until dismissed and sits over the dialog's title when the dialog opens again (the
  window's InfoBar host is above its dialog host): existing behaviour, not changed here.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Wording of the confirmation's verb | "exists" for one item, "exist" otherwise | The counts come first: "1 task already exists here…" |
| Where `RunBusyAsync` builds its card | `UserFeedback`, reusing `LoadingCard` with a `Message` | The plan's step; one card for startup and import |
| Reload after an import | `ReloadAsync` when `ImportAsync` returns `true`, on top of the change notifications | The notifications reload after a 150 ms debounce; the explicit reload shows the result at once |

## Build/test evidence

- Baseline: the run's, recorded in `docs/done/FEATURE-1AE3-PHASE01.md` (clean: 0 warnings, 0 failures).
- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings / 0 errors, no `AVLN` warning.
- `dotnet test --solution Enigma.WorkTracker.slnx`: 837 total, 761 passed, 76 skipped, 0 failed (first
  run, no fix cycle). No test added: Desktop only (no Desktop test project); the import itself is
  PHASE03's, tested there, round trip included.
- The application, run with an empty temporary `ENIGMA_WORKTRACKER_HOME` and driven with UI Automation
  (screenshots of each step):
  - header: Show archived, New project, Import, Export, Refresh; Import enabled with no project;
  - PHASE05's full export: picker "Import from", dialog "Import", everything checked, no chip → Import
    with no confirmation → "Imported 2 projects, 3 topics, 4 tasks and 2 follow-ups: 11 created, 0
    updated."; the page shows ERP and Export becomes enabled, no manual refresh; the 11 stored items
    equal the file's field by field;
  - the same file again: 5 "Update" chips, "— 11 already exist and will be updated"; Legacy unchecked →
    "8 already exist"; Import → "Update existing items" naming 1 project, 2 topics, 3 tasks and 2
    follow-ups; Cancel → the dialog again, Legacy still unchecked, nothing written; Select all → Import
    → Update → "0 created, 11 updated.", the four data files byte-identical before and after;
  - the home's own `projects.json` → "The file could not be imported: … is not an Enigma Work Tracker
    export."; `formatVersion` 99 → "… was created by a newer version of Enigma Work Tracker (format
    version 99)."; nothing changed;
  - another project named "ERP" → the dialog again with "A project named "ERP" already exists." above
    the tree; nothing written;
  - 600 tasks: the "Importing…" card covers the window for about 2 s; 602 items created (log line),
    then, imported again, "Imported 1 project, 1 topic and 600 tasks: 0 created, 602 updated."
  - log: no `[FTL]` or `[WRN]`; the only `[ERR]` lines are the two refused files above.
- Documentation sweep: README — *Import and export* section after *Storage*, *Concepts › Ids* sentence,
  *Project layout* Core row (the plan's step 6). Nothing else made wrong.
