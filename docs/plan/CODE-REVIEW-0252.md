# CODE-REVIEW-0252 — [Medium] Copy-pasted pages and dialogs

**Status:** IN PROGRESS
**Type:** CODE-REVIEW
**Branch:** one per phase — `review/code-review-0252-phase01-debounced-reload`, `review/code-review-0252-phase02-form-dialog`, `review/code-review-0252-phase03-editor-page-base`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `SOLID-05`, severity Medium, of `docs/review/2026-12-29-solution.md`.

## Objective

The reload loop, the form dialog and the editor page exist once each.

## Finding

**Editor pages, reload machinery and dialog plumbing exist as copy-pasted twins**

**Locations**
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/TaskEditorPageViewModel.cs:20-193`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/FollowUpEditorPageViewModel.cs:20-193`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/ProjectsPageViewModel.cs:180-232`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/TopicPageViewModel.cs:118-171`
- `src/Enigma.WorkTracker.Desktop/Services/WorkspaceEditor.cs:286-317`
- `src/Enigma.WorkTracker.Desktop/Services/WorkspaceExchanger.cs:160-190`

**Why it matters** — the two editor pages match line for line, down to the positions of their four catch blocks (95, 148, 154 and 176 in both); the debounce-and-reload code of the two list pages differs by the call it makes; both services carry the same dialog loop. A fix made in one copy has to be remembered in the other — EXC-02 and LOG-01 touch four of these six ranges.

**Recommended fix** — one generic editor-page base (open, save, delete, error handling) with the two pages supplying the service calls and the texts; one debounced-reload class owned by both list pages; one shared form-dialog helper used by both services.

**Rule** — dotnet-di-design (one generic, parameterized implementation over copy-pasted variants); review-standards `reference/solid.md` §Open/closed.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- The two list pages share a 150 ms debounce and a `_reloading` / `_reloadQueued` loop.
- `WorkspaceEditor.RunEditorAsync` / `ShowAsync` and `WorkspaceExchanger` carry the same dialog
  loop.
- `TaskEditorPageViewModel` and `FollowUpEditorPageViewModel` match line for line.
- No behaviour, text or file format changes beyond what the objective says.

## PHASE01 — One debounced reloader

**Status:** DONE

### Steps

1. A class that owns the debounce, the single-flight loop and the loading / error state;
   `ProjectsPageViewModel` and `TopicPageViewModel` give it their load.
2. Tests for coalescing, a request during a load, and the failure state.

### Acceptance criteria

- Neither page has its own timer, flag pair or loop.
- Both pages reload as before.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## PHASE02 — One form-dialog helper

**Status:** DONE

### Steps

1. One class shows a form in a `ContentDialog`, validates, saves, reports a known failure and keeps
   the form open; `WorkspaceEditor` and `WorkspaceExchanger` use it.

### Acceptance criteria

- One dialog loop is left in `Services/`.
- The dialogs keep their titles, buttons and error behaviour.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## PHASE03 — One editor-page base

**Status:** TODO

### Steps

1. A generic base holds open, save, delete, the dirty check and the error handling; the task and
   follow-up pages supply the service calls and the texts.
2. Tests on the base through both pages, over fakes.

### Acceptance criteria

- Each of the two page ViewModels holds only what differs.
- Leaving a dirty form still asks; a failed save still keeps the form.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- The markup the two editor pages share: `XAML-02` (`CODE-REVIEW-81F1`).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Inheritance for the editor pages? | Yes, a generic base | The two pages are the same page over another entity; the review recommends it | Composition with a dozen delegates |
