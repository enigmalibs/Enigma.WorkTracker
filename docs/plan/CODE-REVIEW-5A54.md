# CODE-REVIEW-5A54 — [Medium] Dependency bundle records

**Status:** IN PROGRESS
**Type:** CODE-REVIEW
**Branch:** one per phase — `review/code-review-5a54-phase01-real-collaborators`, `review/code-review-5a54-phase02-settings-sections`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `SOLID-01`, severity Medium, of `docs/review/2026-12-29-solution.md`.

## Objective

The three records that only group constructor parameters are gone, and no constructor grew past
four.

## Finding

**Dependency bundles keep constructors at four parameters without removing a dependency**

**Locations**
- `src/Enigma.WorkTracker.Desktop/Services/ProjectsPageActions.cs:7`
- `src/Enigma.WorkTracker.Desktop/Services/ReminderFeed.cs:17`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/SettingsSections.cs:7`

**Why it matters** — each record exists, by its own comment, to stay within "the house limit of four dependencies"; the consumer unpacks it at once (`ProjectsPageViewModel.cs:40-41`, `ReminderFeed.cs:36`, `SettingsPageViewModel.cs:15-20`), so it still has five to seven collaborators and as many reasons to change. The rule's signal — split the class — is silenced instead of acted on.

**Recommended fix** — give each bundle behaviour, or split its consumer: `ReminderFeedTriggers` becomes one invalidation service that owns both subscriptions and raises a single event; the import and export commands of the projects page move, with `IWorkspaceExchanger`, into a small ViewModel the page exposes; the settings page takes its sections as one ordered collection rendered through data templates.

**Rule** — dotnet-di-design (over-injection); review-standards `reference/solid.md` §Single responsibility.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- Built after `SOLID-09` (`CODE-REVIEW-AA03`) and `SOLID-02` (`CODE-REVIEW-959F`), which change the
  same constructors.
- No behaviour, text or file format changes beyond what the objective says.

## PHASE01 — Reminder invalidation, exchange commands

**Status:** DONE

### Steps

1. `ReminderFeedTriggers` becomes a service that owns both subscriptions (data and settings changes)
   and raises one event.
2. The projects page's import and export commands move, with `IWorkspaceExchanger`, into a small
   ViewModel the page exposes; the view binds through it. `ProjectsPageActions` goes.
3. Tests: one event per kind of change; the commands.

### Acceptance criteria

- `ReminderFeedTriggers` and `ProjectsPageActions` no longer exist.
- Import, export and the reminder badge work as before.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## PHASE02 — Settings sections as one collection

**Status:** TODO

### Steps

1. The settings page takes its sections as one ordered collection and renders them through data
   templates; `SettingsSections` goes.
2. A test for the order; the headless test loads the page.

### Acceptance criteria

- Adding a section means registering it and giving it a template.
- The page shows the same cards in the same order.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Out of scope

- The settings ViewModels themselves.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How is the order kept? | Registration order of a common section interface | The container preserves it, and a test pins it | An `Order` property on each section |
