# CODE-REVIEW-948A — [High] Desktop project has no tests

**Status:** IN PROGRESS
**Type:** CODE-REVIEW
**Branch:** one per phase — `review/code-review-948a-phase01-test-project`, `review/code-review-948a-phase02-forms-and-settings`, `review/code-review-948a-phase03-headless-views`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `TEST-01`, severity High, of `docs/review/2026-12-29-solution.md`.

## Objective

The Desktop project has a unit-test project that covers its pure functions, its forms and settings
ViewModels, and loads each view once.

## Finding

**The Desktop project has no tests**

**Locations**
- `src/Enigma.WorkTracker.Desktop/Enigma.WorkTracker.Desktop.csproj:1`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Assistant/AssistantPanelViewModel.cs:404`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Assistant/AssistantPanelViewModel.cs:413`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Assistant/AssistantPanelViewModel.cs:420`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/AssistantSettingsViewModel.cs:182`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TopicPageView.axaml.cs:17`
- `src/Enigma.WorkTracker.Desktop/Views/ReorderGesture.cs:12`
- `src/Enigma.WorkTracker.Desktop/Views/EdgeAutoScroll.cs:75`

**Why it matters** — 8,050 lines of C#, with every ViewModel, the navigation, the dialog and import/export orchestration and the drag-reorder maths, are verified by hand only: the 835 passing tests stop at the two libraries. The pure functions already made `internal` for testing (listed) have no test project to reach them and the csproj has no `InternalsVisibleTo`, unlike Core and Assistant. Regressions in command enabling, error handling and reload logic surface only in the running app.

**Recommended fix** — add `tests/Enigma.WorkTracker.Desktop.UnitTests` (xunit.v3, `net10.0`, in the `.slnx`) and an `InternalsVisibleTo` for it; start with the pure seams listed and the ViewModels that need no dispatcher (editor forms, settings sections over fake stores), then cover the page ViewModels once SOLID-09 has removed the dispatcher statics, or under `Avalonia.Headless.XUnit`.

**Rule** — review-standards `reference/tests.md` §Presence; xunit-v3 *Naming*.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- `SOLID-09` (`CODE-REVIEW-AA03`) later removes the dispatcher and timer statics; the page
  ViewModels are tested in its last phase, when nothing else is needed to run them.
- The Core and Assistant test projects have fakes (`FakeAppSettingsStore`, `FixedTimeProvider`,
  `InMemoryWorkTrackerStore`) that are internal to them.
- Every later XAML item of this run needs a guard: a view whose bindings or resources no longer
  load.
- No behaviour, text or file format changes beyond what the objective says.

## PHASE01 — Test project and the pure functions

**Status:** DONE

### Steps

1. `tests/Enigma.WorkTracker.Desktop.UnitTests` (xunit.v3, `net10.0`, coverage extension), in the
   `.slnx`; `InternalsVisibleTo` in the Desktop csproj; the README's project table.
2. Tests for the seams the review lists: `LimitNotice`, `DescribeSignIn`, `DescribeLastTurn`,
   `AssistantSettingsViewModel.Summarize`, `TopicSplit`, `ReorderGesture`, `EdgeAutoScroll`'s speed
   function; and the presentation helpers (`DisplayText`, `ExchangeText`, `ToolActivityText`,
   `TopicOptions`).

### Acceptance criteria

- The project builds with 0 warnings and runs as part of `dotnet test --solution`.
- Each listed function has tests for its boundaries.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## PHASE02 — Forms and settings ViewModels

**Status:** TODO

### Steps

1. Fakes in the test project: user feedback (records), settings store, storage factory, page
   navigator; source-linked from the sibling projects where one exists.
2. Tests for the editor forms (project, topic, task, follow-up: validation, draft built, dirty
   state) and the settings sections (appearance, reminders, file access, sign-in, storage) over the
   fakes.

### Acceptance criteria

- Command enabling, saved values and the error path of each covered ViewModel are asserted.
- No test needs an Avalonia application or a dispatcher.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## PHASE03 — Headless load test of the views

**Status:** TODO

### Steps

1. `Avalonia.Headless` (test project only, same version as the Avalonia set) with one session for
   the assembly.
2. One test per view: construct it with its ViewModel over fakes, attach it to a headless window,
   run layout; fail on an exception or a logged binding error.

### Acceptance criteria

- Every page, dialog and settings view is loaded by a test.
- Breaking a resource key or a binding path in a view makes a test fail (tried once by hand).
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- Tests of the page ViewModels that still need the dispatcher: `SOLID-09` (`CODE-REVIEW-AA03`).
- Pixel comparisons.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where do page ViewModel tests go? | Last phase of the `SOLID-09` (`CODE-REVIEW-AA03`) item | The review orders it that way: they need the statics gone | Testing them here through a headless dispatcher, then rewriting them |
| Add `Avalonia.Headless`? | Yes, in the test project only | The review names it, and the XAML items need a guard | Off-screen renders by hand only |
