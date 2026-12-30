# CODE-REVIEW-94C9 — [Low] Settings saved per keystroke

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-94c9-save-on-commit`
**Run:** review/2026-12-29-solution-review-fixes

**Finding:** `PERF-05`, severity Low, of `docs/review/2026-12-29-solution.md`.

## Objective

Typing a path or a number saves once.

## Finding

**The settings file is rewritten on every keystroke**

**Locations**
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/AssistantSettingsViewModel.cs:88-99`
- `src/Enigma.WorkTracker.Desktop/Views/Settings/AssistantSettingsView.axaml:34`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/ReminderSettingsViewModel.cs:31`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/ReminderSettingsViewModel.cs:35`

**Why it matters** — the setters save at once. The executable path is a two-way bound text box, so typing a path writes `settings.json` and raises the settings-changed event — which the assistant panel and the settings views react to — once per character, saving a series of half-typed paths on the way.

**Recommended fix** — save on commit: `UpdateSourceTrigger=LostFocus` on the text box, or a debounced save in the ViewModel; keep the immediate save for selections.

**Rule** — review-standards `reference/performance.md` §I/O and data access.

Line numbers are those of the review (`develop @ 58fb80e`); earlier items of this run move them.

## Context & constraints

- A save raises the settings-changed event, which the assistant panel and the settings cards follow.
- No behaviour, text or file format changes beyond what the objective says.

## Steps

1. The path box commits when it loses the focus or on Enter; the two number editors save after a
   short pause, or on commit if the control offers it.
2. Selections keep saving at once. Leaving the page saves what is pending.
3. Tests with the manual clock.

## Acceptance criteria

- Typing a path of n characters writes `settings.json` once.
- `dotnet build Enigma.WorkTracker.slnx`: 0 errors, 0 warnings, no `AVLN` line; the whole suite has no
  failure the baseline did not have.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Debounce or commit for the path? | Commit | A pause in the middle of a path would still save half of it | Debounce |
