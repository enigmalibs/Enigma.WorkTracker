# CODE-REVIEW-02AD — [Low] Hand-written backing field

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-02ad-field-keyword`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `MVVM-01`, severity Low, of `docs/review/2026-12-29-solution.md`.

## Objective

`ShowArchived` has the house shape.

## Finding

**One observable property keeps a hand-written backing field**

**Locations**
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/ProjectsPageViewModel.cs:29`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/ProjectsPageViewModel.cs:66-69`

**Why it matters** — `_showArchived` with `SetProperty(ref _showArchived, value)` is the only property of the project that does not use the `field` keyword; a reader has to check whether the field is touched elsewhere. Everything else in the dimension conforms: explicit properties, get-only commands created in constructors, private handlers, no generator attribute.

**Recommended fix** — the house shape: a block-bodied setter on `SetProperty(ref field, value)` with the reload inside, and no declared field.

**Rule** — communitytoolkit-mvvm *Observable properties*.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- `ProjectsPageViewModel` reads `_showArchived` in its load.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. Block-bodied setter on `SetProperty(ref field, value)` with the reload inside; no declared field.
2. A test that a change reloads and an unchanged value does not.

## Acceptance criteria

- No observable property in Desktop has a declared backing field.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Own item although an earlier one edits the file? | Yes | One item per finding was asked for | Folding it into `SOLID-05` (`CODE-REVIEW-0252`) |
