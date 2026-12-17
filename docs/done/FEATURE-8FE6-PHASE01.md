# FEATURE-8FE6-PHASE01 — Reminder list & tiles

## Summary

The Dashboard replaces its placeholder with a port of Beacon's:
- **Header:** today's long date and a Refresh button.
- **Tiles:** four counts, Overdue (red when not zero), Due today, Due soon and Blocked.
- **Reminders**, grouped by severity. Each row shows its icon, title, `Project › Topic` as a link that
  opens the topic on the Projects page, detail, date and tag chips, plus **Open** (the task editor) and
  **Done** buttons.
- **Empty state:** "Nothing needs your attention."
- **`ReminderFeed`** is ported unchanged: change notifications from any thread are coalesced and posted
  to the UI thread, and a 15-minute timer follows the change of day. It returns the unfiltered list.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Desktop/Services/ReminderFeed.cs` (ported)
- `src/Enigma.WorkTracker.Desktop/ViewModels/Dashboard/ReminderGroupViewModel.cs` (ported),
  `ReminderItemViewModel.cs` (ported)

Modified:
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/DashboardPageViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/DashboardPageView.axaml`
- `src/Enigma.WorkTracker.Desktop/Composition/ServiceCollectionExtensions.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-8FE6.md`

## Deviations & follow-ups

- **`IsTask` removed** from `ReminderItemViewModel`. Every WorkTracker reminder is about a task
  (`Reminder.TaskId` is not nullable), so Done is always available and the follow-up branch of
  `OpenAsync` is gone.
- **Additions to the item:** `OpenTopicAutomationName` (the link's accessible name) and `HasTags`.
- **Link style.** The location's link-style button uses a local `Button.link` style in the page, with
  the accent brush and an underline on hover.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Tags on a reminder row | Chips after the detail and date | The item carries `Tags` (plan step 2); showing them makes the PHASE02 tag filter readable |
| The overdue warning on the first load | Kept from Beacon | Part of the ported behaviour; it is not about follow-ups or the assistant |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- `dotnet build`: Build succeeded, 0 warnings (XAML included), 0 errors.
- `dotnet test`: total 403, succeeded 334, failed 0, skipped 69 (the three server contract classes).
- **Launch check** on a new temporary home: alive after 8 s, newest log without `[ERR]`/`[FTL]`.
- **Extra launch** with one urgent task overdue since 2026-12-01: alive after 8 s, no error, and the
  task collection loaded. The Dashboard is the start page, so the reminder load and the row templates
  ran in this check.
- **Search** for `FollowUp|Assistant`, ignoring case, in `ViewModels/Dashboard/`,
  `DashboardPageViewModel.cs` and `DashboardPageView.axaml`: no match.
- **Inspection:** `DashboardPageViewModel(ReminderFeed, ITaskEditorDialog, IPageNavigator, IUserFeedback)`
  has four parameters and four tile counts: `OverdueCount`, `DueTodayCount`, `DueSoonCount`,
  `BlockedCount`.
- §7 sweep: no doc describes the Dashboard yet, so nothing to edit.
