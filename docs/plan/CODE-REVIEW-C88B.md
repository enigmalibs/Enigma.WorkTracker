# CODE-REVIEW-C88B — [Low] Lists rebuilt on each reload

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-c88b-in-place-update`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `PERF-04`, severity Low, of `docs/review/2026-12-29-solution.md`.

## Objective

A reload changes only the rows that changed.

## Finding

**Bound collections are rebuilt with `Clear` and `Add` on each reload**

**Locations**
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/ProjectsPageViewModel.cs:241-250`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/DashboardPageViewModel.cs:192-198`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/DashboardPageViewModel.cs:221-236`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/DashboardPageViewModel.cs:255-267`

**Why it matters** — each reload raises one collection event per item and re-creates every row, focus and scroll position included, when a single item changed. The collections are small, hence Low; the two topic lists already avoid it with `DeferRefresh`.

**Recommended fix** — update in place by id (update, insert, remove), or put these lists behind the same `CollectionView` with `DeferRefresh` that `TopicTasksViewModel` uses.

**Rule** — review-standards `reference/performance.md` §Collections.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- The rows are ViewModels with state: expansion, focus.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. A small helper brings an `ObservableCollection` to a wanted list by key: keep, update, move,
   insert, remove.
2. The projects page and the dashboard use it; their rows accept new values.
3. Tests: no event for an unchanged list, one for one change, order.

## Acceptance criteria

- Reloading unchanged data raises no collection event on either page.
- A project's expansion survives a reload.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- The two topic lists, which already defer.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| In place or `DeferRefresh`? | In place | It keeps the row, its focus and the scroll position; a refresh still rebuilds | `CollectionView` |
