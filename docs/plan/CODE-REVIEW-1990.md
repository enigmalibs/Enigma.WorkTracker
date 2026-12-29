# CODE-REVIEW-1990 — [Low] Pluralisation duplicated

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-1990-count-helper`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `SOLID-07`, severity Low, of `docs/review/2026-12-29-solution.md`.

## Objective

"1 task" / "2 tasks" is decided in one place per project.

## Finding

**Pluralisation is re-implemented beside the existing helper**

**Locations**
- `src/Enigma.WorkTracker.Desktop/Services/WorkspaceEditor.cs:256`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/ProjectNodeViewModel.cs:45-47`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicNodeViewModel.cs:35`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicNodeViewModel.cs:38`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicPaneViewModel.cs:57`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicPaneViewModel.cs:61`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicTasksViewModel.cs:207`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicTimelineViewModel.cs:203`
- `src/Enigma.WorkTracker.Core/Reminders/ReminderCalculator.cs:133`

**Why it matters** — "1 task" or "2 tasks" is decided by hand in nine places although `Presentation/ExchangeText.cs:31` already holds a count helper; a wording or a localisation change has to find them all.

**Recommended fix** — move the helper to a neutral name in `Presentation/` and use it at the eight Desktop sites; Core keeps one helper of its own.

**Rule** — dotnet-di-design (one implementation over copies).

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- `ExchangeText.Count(int, noun)` is the existing helper.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. Move the helper to a neutral class in `Presentation/`; use it at the eight Desktop sites.
2. Core keeps `ReminderCalculator.Days` as its only one.
3. Tests for 0, 1, 2 and an irregular noun if one is used.

## Acceptance criteria

- No `== 1 ?` choice of a noun in Desktop outside the helper.
- The texts shown are the same.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- Localisation.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Share the helper with Core? | No | It is display text; Core has one use | A public helper in Core |
