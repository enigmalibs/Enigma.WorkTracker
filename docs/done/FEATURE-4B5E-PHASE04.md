# FEATURE-4B5E-PHASE04 — Reminder engine

## Summary

Ported Beacon's reminder engine without the follow-up rules. `ReminderCalculator.Calculate` is still
a static, pure function. It now receives the tasks, topics and projects, and keeps the seven task
rules exactly as they were: order, severities, texts and final ordering. A task whose topic or project
is missing or archived produces no reminder. Each reminder carries its task's topic and project (ids
and names) and the task's tags. The new `ReminderFilter` narrows the list by project, topic or tag.
`ReminderService` reads the three collections straight from `IWorkTrackerStore`, calls the
calculator with today's local date, then applies the filter.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Core/Reminders/Reminder.cs`, `ReminderCalculator.cs`, `ReminderFilter.cs`,
  `ReminderService.cs`
- `tests/Enigma.WorkTracker.Core.UnitTests/Reminders/ReminderCalculatorTests.cs`,
  `ReminderServiceTests.cs`, `ReminderFilterTests.cs`

Modified: `docs/roadmap.md`, `docs/plan/FEATURE-4B5E.md` (FEATURE-4B5E is now `DONE`).

## Deviations & follow-ups

- None from the plan. `ReminderService` reads the store directly, as the plan's constructor says,
  instead of going through `ITaskService` as Beacon did. As a result, the archived-parent rule lives
  in one place: the calculator.
- `ReminderService` is not registered in DI yet. FEATURE-7CD8 PHASE04 wires every Core service.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where the rule's kind, severity and text are built | A private `Rule` record, wrapped into a `Reminder` once the task's parents are known | Keeps `ForTask` as close to Beacon's as possible |
| Tag comparison in `ReminderFilter` | Ordinal on the trimmed, lower-cased tag | Tags are stored lower-case (PHASE03) |
| Task with a topic that has no project | No reminder (treated as a missing parent) | Same rule as a missing topic |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- `dotnet build`: 0 warnings, 0 errors.
- `dotnet test`: total 167, succeeded 167, failed 0, skipped 0 (46 new tests).
- Search (ripgrep over `src/` and `tests/`, untracked files included) for `FollowUpReviewDue`,
  `MeetingOpenActions` and `RecentMeetingDays`: no match.
- `ReminderCalculator` is a `static class` whose only inputs are its arguments: no service, clock or
  settings store.
- New tests: archived topic, archived project, missing parent, names and tags carried, filter by
  project, topic, tag and combined, service filter and archived parents. Beacon's task-rule tests are
  ported unchanged.
