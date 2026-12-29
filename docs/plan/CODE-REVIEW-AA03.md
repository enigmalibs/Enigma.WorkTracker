# CODE-REVIEW-AA03 — [Medium] ViewModels tied to Avalonia

**Status:** IN PROGRESS
**Type:** CODE-REVIEW
**Branch:** one per phase — `review/code-review-aa03-phase01-ui-dispatcher`, `review/code-review-aa03-phase02-view-types`, `review/code-review-aa03-phase03-page-viewmodel-tests`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `SOLID-09`, severity Medium, of `docs/review/2026-12-29-solution.md`.

## Objective

The Desktop ViewModels and services run in a plain unit test: no dispatcher, timer, geometry,
file-type or view static in them.

## Finding

**ViewModels and services are tied to Avalonia statics and types**

**Locations**
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/ProjectsPageViewModel.cs:58`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/ProjectsPageViewModel.cs:185`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/TopicPageViewModel.cs:49`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/TopicPageViewModel.cs:123`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/AssistantSettingsViewModel.cs:131`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/AssistantSettingsViewModel.cs:201`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/StorageSettingsViewModel.cs:169`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Assistant/AssistantPanelViewModel.cs:450`
- `src/Enigma.WorkTracker.Desktop/ViewModels/FollowUps/FollowUpCardViewModel.cs:49`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Tasks/TaskRowViewModel.cs:58`
- `src/Enigma.WorkTracker.Desktop/Services/ReminderFeed.cs:54`
- `src/Enigma.WorkTracker.Desktop/Services/ReminderFeed.cs:74`
- `src/Enigma.WorkTracker.Desktop/Services/WorkspaceEditor.cs:42`
- `src/Enigma.WorkTracker.Desktop/Services/WorkspaceEditor.cs:68`
- `src/Enigma.WorkTracker.Desktop/Services/WorkspaceEditor.cs:147`
- `src/Enigma.WorkTracker.Desktop/Services/WorkspaceEditor.cs:173`
- `src/Enigma.WorkTracker.Desktop/Services/AboutDialogService.cs:21`

**Why it matters** — `Dispatcher.UIThread`, `new DispatcherTimer`, `FilePickerFileType`, `Geometry` and directly constructed views sit in the classes that hold the application logic, so none of them runs in a plain unit test — the practical reason behind TEST-01 — and the debounce and refresh timing cannot be driven by the `TimeProvider` the rest of the app already injects.

**Recommended fix** — inject two small abstractions implemented once over Avalonia: a UI dispatcher (`Post`) and a timer built on `TimeProvider`. ViewModels expose the icon as `PhosphorIcon` and the view picks the geometry; file-type filters move behind a Desktop picker service; dialog views come from a factory.

**Rule** — dotnet-di-design (no statics for what tests must substitute, no `new` of collaborators); review-standards `reference/solid.md` §Dependency inversion.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- `TimeProvider` is registered by Core. The remaining timers are in the reloader (after `SOLID-05`
  (`CODE-REVIEW-0252`)) and `ReminderFeed`.
- Icons are `Geometry` in `FollowUpCardViewModel` and `TaskRowViewModel`, through `KindIcons`.
- No behaviour, text or file format changes beyond what the objective says.

## PHASE01 — UI dispatcher and timer abstractions

**Status:** DONE

### Steps

1. `IUiDispatcher` (post, access check) with one Avalonia implementation; a timer class over
   `TimeProvider` that ticks through it.
2. Replace `Dispatcher.UIThread` and `DispatcherTimer` in ViewModels and services.
3. A test dispatcher that runs posts on demand, and a manual `TimeProvider`.

### Acceptance criteria

- No `Avalonia.Threading` in `ViewModels/`, and in `Services/` only in the implementation.
- The debounce and the 15-minute refresh are tested with a manual clock.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## PHASE02 — Icons, file types and dialog views

**Status:** TODO

### Steps

1. ViewModels expose a `PhosphorIcon`; a converter in the views gives the geometry.
2. File-type filters move behind a Desktop picker service that speaks of exports, not of Avalonia
   types.
3. Dialog views come from a factory keyed by ViewModel type.

### Acceptance criteria

- No `Geometry`, `FilePickerFileType` or `new …View` in a ViewModel, nor in a service other than the
  picker and the factory.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## PHASE03 — Tests of the page ViewModels

**Status:** TODO

### Steps

1. Projects, topic, dashboard, settings, the two editor pages and the main window ViewModel over
   fakes: load, reload on a data change, commands, error state.

### Acceptance criteria

- Each page ViewModel has tests for its load, its error state and its main commands.
- They run without a headless application.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- Controls and code-behind, which belong to Avalonia.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Use `FakeTimeProvider` from Microsoft? | No, a small manual provider in the test project | The test projects already have their own fixed one; no new package | `Microsoft.Extensions.TimeProvider.Testing` |
