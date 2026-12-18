# FEATURE-BAD1-PHASE01 — Task kind icons on the dashboard

## Summary

Each Dashboard reminder now shows its task's **kind** icon (the same one the topic cards and the kind
picker use) instead of a reason icon. The severity colour stays on it: `EnigmaErrorBrush` for
Critical, `EnigmaWarningBrush` for High, the default foreground for Medium and Low. The reason itself
is still in the row's detail text ("Overdue by 2 days", "Blocked", …).

To get there, `Reminder` (Core) carries the task's kind as a new last positional parameter,
`ActivityKind TaskKind`, which `ReminderCalculator` fills from `task.Kind`. `ReminderItemViewModel`
takes its `Icon` from `KindIcons.IconOf` and adds `KindLabel`, which the view shows as the icon's
tooltip and uses as its automation name.

## Files/modules touched

- Modified: `src/Enigma.WorkTracker.Core/Reminders/Reminder.cs`
- Modified: `src/Enigma.WorkTracker.Core/Reminders/ReminderCalculator.cs`
- Modified: `src/Enigma.WorkTracker.Desktop/ViewModels/Dashboard/ReminderItemViewModel.cs`
- Modified: `src/Enigma.WorkTracker.Desktop/Views/Pages/DashboardPageView.axaml`
- Modified: `tests/Enigma.WorkTracker.Core.UnitTests/Reminders/ReminderCalculatorTests.cs`
- Modified: `tests/Enigma.WorkTracker.Core.UnitTests/Reminders/ReminderFilterTests.cs`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-BAD1.md`

## Deviations & follow-ups

- The plan put the tooltip and automation name on the `ei:Icon` itself. `ei:Icon` is a custom-rendered
  `Control` with no background, so it hit-tests only the glyph's strokes and the tooltip would rarely
  show. The icon now sits in a `Panel Background="Transparent"` that carries both. The `critical` /
  `high` classes stay on the icon, so the `ei|Icon.critical` / `ei|Icon.high` styles are unchanged.
- The assistant's `ReminderDto` doesn't carry the task kind (out of scope by plan).
- Line endings: the touched `.cs`/`.axaml` files are CRLF in the working copy while `.gitattributes`
  says `eol=lf`; git normalizes them on commit. No action taken (recommendation only).

## Build/test evidence

Run baseline, taken on `feature/2026-12-18-dashboard-kind-icons-release` at `c12ec13` before the first
dev branch: `dotnet build Enigma.WorkTracker.slnx` 0 warnings, 0 errors;
`dotnet test --solution Enigma.WorkTracker.slnx` 710 total, 634 passed, 76 skipped, 0 failed. No
pre-existing warning or failure. (The 76 skips are the database-server, Claude Code and browser tests,
off unless turned on.)

- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.WorkTracker.slnx`: 714 total, 638 passed, 76 skipped, 0 failed.
- New test: `ReminderCalculatorTests.Reminder_CarriesTheKindOfTheTask` (4 cases: Meeting overdue,
  PhoneCall due today, Bug due soon, General).
- Checked in the running app (Debug build, temporary `ENIGMA_WORKTRACKER_HOME` seeded with five tasks,
  window captured): an overdue Meeting shows the red users icon under Critical; a Phone call due today
  and a blocked Bug show orange phone and bug icons under High; an Email due soon and a stale
  Documentation task show default-coloured envelope and document icons.

## Documentation sweep

Nothing made stale. README's "The kind is shown as an icon" and its Dashboard paragraph are still true.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where do the tooltip and automation name go? | A transparent `Panel` around the icon | The icon alone hit-tests only its strokes |
| Position of `TaskKind` in the record | Last positional parameter | Keeps every existing argument in place; only two constructor calls to update |
