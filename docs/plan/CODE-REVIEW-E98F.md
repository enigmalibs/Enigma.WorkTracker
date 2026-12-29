# CODE-REVIEW-E98F — [Medium] Node-kind checks repeated

**Status:** IN PROGRESS
**Type:** CODE-REVIEW
**Branch:** one per phase — `review/code-review-e98f-phase01-exchange-node-types`, `review/code-review-e98f-phase02-workspace-node-actions`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `SOLID-06`, severity Medium, of `docs/review/2026-12-29-solution.md`.

## Objective

What differs between kinds of node is written once, on the node types.

## Finding

**Node-kind checks are repeated instead of living on the node types**

**Locations**
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/ProjectsPageViewModel.cs:145-172`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/ProjectsPageViewModel.cs:288-293`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/ProjectsPageViewModel.cs:302-307`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/ProjectsPageViewModel.cs:316-321`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/ProjectsPageViewModel.cs:330-335`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/ProjectsPageViewModel.cs:344-349`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml.cs:271`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml.cs:316`
- `src/Enigma.WorkTracker.Core/Exchange/ExchangeTree.cs:101-113`
- `src/Enigma.WorkTracker.Core/Exchange/ExchangeTree.cs:135`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Exchange/ExchangeNodeViewModel.cs:83-108`

**Why it matters** — every command of the projects page asks "project or topic?" again, and `ExchangeNode` is one class with a `Kind` and four nullable payloads that each consumer switches on and unwraps with `!` (STYLE-01). A third node kind, or a new action, means editing each chain; a missed one compiles and does nothing.

**Recommended fix** — put the behaviour on the nodes: abstract members on `WorkspaceNodeViewModel` (edit, toggle archived, move, delete, drag level, ghost template key) implemented by the project and the topic node; make `ExchangeNode` a small hierarchy, one sealed record per kind with a non-null payload, so the switches become pattern matches without `!`.

**Rule** — review-standards `reference/solid.md` §Open/closed, §Liskov substitution.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- Two families: `ExchangeNode` in Core (the import/export tree) and `WorkspaceNodeViewModel` in
  Desktop (the projects page).
- `ExchangeNode` holds state (`_isIncluded`) and links to its parent and children.
- No behaviour, text or file format changes beyond what the objective says.

## PHASE01 — One exchange node class per kind

**Status:** DONE

### Steps

1. `ExchangeNode` becomes abstract; sealed classes for project, topic, task, follow-up and group
   carry a non-null payload.
2. `ExchangeTree.Selected` and `Count` and `ExchangeNodeViewModel` match on the type;
   `ExchangeNodeKind` goes if nothing reads it any more.
3. The existing tree tests are adapted to the types; behaviour is unchanged.

### Acceptance criteria

- No `!` and no nullable payload in `Exchange/ExchangeNode*.cs`, `ExchangeTree.cs` or
  `ExchangeNodeViewModel.cs`.
- The export and import tests pass with the same expectations.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## PHASE02 — Workspace nodes own their actions

**Status:** TODO

### Steps

1. Abstract members on `WorkspaceNodeViewModel` for edit, archive, move, delete, the siblings it
   moves among, and what the drag needs (level, ghost template key), implemented by the project and
   the topic node.
2. `ProjectsPageViewModel`'s commands call the node; the type tests go from the ViewModel and from
   the two sites of the view.

### Acceptance criteria

- No `is ProjectNodeViewModel` / `is TopicNodeViewModel` chain is left in `ProjectsPageViewModel`.
- Edit, archive, move, delete and drag behave as before for both kinds.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- How the view finds a row or its tile: `XAML-01` (`CODE-REVIEW-69FE`).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Records, as the review says? | Sealed classes | The nodes are mutable and link both ways: a record's generated equality and `ToString` would recurse | Records |
