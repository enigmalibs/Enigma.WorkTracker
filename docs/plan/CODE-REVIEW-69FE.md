# CODE-REVIEW-69FE — [Medium] Code-behind reads templates

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-69fe-drag-parts`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `XAML-01`, severity Medium, of `docs/review/2026-12-29-solution.md`.

## Objective

Reordering finds its rows and tiles by an explicit mark, and expanding a tile has one path.

## Finding

**Code-behind depends on the shape of templates and walks the visual tree**

**Locations**
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml.cs:108-114`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml.cs:271-272`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml.cs:356-357`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml.cs:384-412`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml.cs:415-436`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TopicPageView.axaml.cs:207-208`

**Why it matters** — the drag-reorder code finds its tile as "the second child of a three-child `StackPanel`", recognises rows by walking ancestors and class names, and picks the ghost template by resource key; reshaping the row template in the `.axaml` breaks reordering with no build error. The header tap flips `IsExpanded` in code-behind although `ToggleExpandedCommand` exists (`ViewModels/Projects/ProjectNodeViewModel.cs:50`), so one action has two paths.

**Recommended fix** — mark the parts the gesture needs with an attached property on the row and its tile instead of inferring them from the tree, have the nodes expose the ghost template key (SOLID-06), and bind the header tap to `ToggleExpandedCommand`.

**Rule** — review-standards `reference/xaml.md` §Code-behind.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- Built after `SOLID-06` (`CODE-REVIEW-E98F`), whose nodes give the drag level and the ghost
  template key.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. An attached property marks the draggable row, its tile and its handle in the templates; the
   code-behind reads the mark instead of child positions, ancestor types and class names.
2. The header tap runs `ToggleExpandedCommand`.
3. The right-press rule of the topic page's timeline uses the same helper if it can.
4. Headless tests: the marks are found on a project and a topic row; a tap toggles.

## Acceptance criteria

- No `Children[1]`, `Children.Count` or class-name test in `ProjectsPageView.axaml.cs`.
- Dragging a project and a topic still works in a headless pointer test or an off-screen run.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- The repeated markup of the same templates: `XAML-02` (`CODE-REVIEW-81F1`).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Attached property or behaviour class? | Attached property | The review's fix; the gesture code stays where it is | Rewriting the gesture as a behaviour |
