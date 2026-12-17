# FEATURE-8FE6-PHASE02 — Filters & reminder settings

## Summary

The Dashboard gains a filter bar above the tiles:
- **Three boxes:** Project, Topic and Tag. The Topic box is enabled only once a project is chosen, and
  choosing another project resets it. A "Clear filters" button shows while any filter is set.
- **Options** come from the last unfiltered load. Each list starts with its "All …" entry (`null`
  value), then lists projects by name, the selected project's topics by name, and tags alphabetically.
  After each reload a choice is kept only while it is still offered.
- **Tiles and groups** are computed from
  `new ReminderFilter { ProjectId, TopicId, Tag }.Apply(unfiltered)`, the only filter implementation.
- **Empty states:** "Nothing needs your attention." when there are no reminders at all, and "Nothing
  matches the filter." with "Clear filters" when the filter hides them all.

The Settings page gains a **Reminders** section after Storage, a port of Beacon's with two values: "Due
soon" and "Waiting becomes stale after" (days, 1–60). A valid change is saved at once. `ReminderFeed`
now also listens to the settings store's `Changed` event, so a save refreshes a visible Dashboard.

## Files/modules touched

Created:
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/ReminderSettingsViewModel.cs` (ported)
- `src/Enigma.WorkTracker.Desktop/Views/Settings/ReminderSettingsView.axaml(.cs)` (ported)

Modified:
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/DashboardPageViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/DashboardPageView.axaml`
- `src/Enigma.WorkTracker.Desktop/Services/ReminderFeed.cs`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Settings/SettingsSections.cs`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/SettingsPageViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/SettingsPageView.axaml`
- `src/Enigma.WorkTracker.Desktop/Composition/ServiceCollectionExtensions.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-8FE6.md`

## Deviations & follow-ups

- **Refresh on a settings save.** The plan says a save refreshes the Dashboard "as in Beacon". Beacon's
  `ReminderFeed` did not listen to the settings store; its Dashboard only reloaded when it appeared.
  Here the feed subscribes to `IAppSettingsStore.Changed` as the plan asks.
- **`ReminderFeedTriggers`.** The feed's constructor would then have needed five dependencies, so
  `IDataChangeNotifier` and `IAppSettingsStore` are grouped in a new record, registered as a singleton.
  This follows the `SettingsSections` pattern.
- **Visibility flags.** Two flags are added, `ShowsNoMatch` and `HasReminders`. The list's visibility
  now binds to `HasReminders` instead of `!IsEmpty`.
- **Runtime gap:** the filter boxes and the settings editors were not exercised by hand; see the
  evidence below.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How the feed gets a fifth trigger within 4 constructor parameters | A `ReminderFeedTriggers(Notifier, Settings)` record | Same pattern as `SettingsSections`; no change to the feed's public API |
| Initial selection before the first load | "All" entries set without applying the filter | Applying it on empty data would briefly show "Nothing needs your attention." |
| Filter reset on "Clear filters" | Project and Tag back to "All", Topic options rebuilt, one filter pass | Avoids three passes and a flicker |
| Width of the settings editors | 200 (Beacon: 180) | The longer "Waiting becomes stale after" title fits on one line |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0F8A-PHASE01.md` (empty, strict rule).

- `dotnet build`: Build succeeded, 0 warnings (XAML included), 0 errors.
- `dotnet test`: total 403, succeeded 334, failed 0, skipped 69 (the three server contract classes).
  `ServiceCollectionExtensionsTests` (`ValidateOnBuild`) resolves the new `ReminderFeedTriggers`.
- **Launch check** on a new temporary home: alive after 8 s, newest log without `[ERR]`/`[FTL]`.
- **Extra launch** with 2 projects, 2 topics and 3 tasks: one overdue (tags `erp, client`), one blocked
  (tag `design`) and one due soon. Alive after 8 s, no error, and the task collection loaded. The
  Dashboard is the start page, so the option lists were built in this check.
- **Inspection of `DashboardPageViewModel.cs`:** `ApplyFilter` filters only through
  `ReminderFilter.Apply`, and the constructor still has four parameters.
- **Search** for `RecentMeeting` in `src/`: 0 occurrences.
- **§7 sweep:** no document outside `docs/plan`, `docs/done` and the roadmap mentions the Dashboard or
  the reminder settings, so nothing to edit.
