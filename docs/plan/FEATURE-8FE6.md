# FEATURE-8FE6 — Dashboard

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase — `feature/feature-8fe6-phase01-reminder-list`, `feature/feature-8fe6-phase02-filters-reminder-settings`
**Run:** feature/2026-12-17-feature-0f8a-plus-6

## Objective

The Dashboard shows what needs attention across every project and topic — overdue, due today, due
soon, blocked, urgent, ready to test, waiting too long — as Beacon's does, and lets the user narrow it
to one project, one topic or one tag. The reminder thresholds are set in Settings.

## Context & constraints

- Depends on `FEATURE-4B5E` (reminder engine), `FEATURE-7CD8` (services registered) and
  `FEATURE-71C3` (`ITaskEditorDialog`, `IPageNavigator.OpenTopic`, `DisplayText`).
- Reference in `C:\Dev\EnigmaLibs\Enigma.Beacon\src\Enigma.Beacon.Desktop`:
  `ViewModels/Pages/DashboardPageViewModel.cs`, `Views/Pages/DashboardPageView.axaml(.cs)`,
  `ViewModels/Dashboard/ReminderGroupViewModel.cs`, `ViewModels/Dashboard/ReminderItemViewModel.cs`,
  `Services/ReminderFeed.cs`, `ViewModels/Settings/ReminderSettingsViewModel.cs`,
  `Views/Settings/ReminderSettingsView.axaml(.cs)`. **Never modify the Beacon repository.**
- House rules for the Desktop project: `CommunityToolkit.Mvvm` without source generators; at most
  four constructor parameters per class; compiled bindings with `x:DataType`; theme brushes through
  `{DynamicResource Enigma…Brush}`; `AutomationProperties.Name` on icon buttons; `using` directives at
  file scope above the `namespace` line.
- Paths are under `src/Enigma.WorkTracker.Desktop/`.

### Porting rules

They apply to every step that says "port".

1. Copy the named file from Beacon to the same relative path, with `Enigma.Beacon` replaced by
   `Enigma.WorkTracker` in folder, project and file names.
2. Rename inside the file: namespace `Enigma.Beacon` → `Enigma.WorkTracker`; a type or member prefix
   `Beacon` → `WorkTracker`; "Enigma.Beacon" or "Beacon" shown to the user → "Enigma.WorkTracker" or
   "WorkTracker".
3. Keep the behaviour, the XML documentation and the code style. Remove only what the step lists.
4. If a ported file needs a type that no phase so far provides, and the step does not say what to do,
   port that type's file too and name it under *Deviations & follow-ups* in the completion record.

## Decisions

- The reminder list, its grouping by severity, its texts and its two row actions (Open, Done) are
  Beacon's. Reminders about follow-ups are gone with the review date.
- Tiles: **Overdue**, **Due today**, **Due soon**, **Blocked** — the counts of the reminder kinds
  `TaskOverdue`, `TaskDueToday`, `TaskDueSoon` and `TaskBlocked`. "Due soon" replaces Beacon's
  "Reviews due".
- Each row shows where the task lives as `Project › Topic`; a click opens that topic on the Projects
  page.
- Filters: Project, then Topic (the topics of the chosen project), then Tag. The choices are built
  from the reminders currently loaded, so a choice never leads to an empty list. The tiles count the
  filtered list. The filter lasts for the session and is not saved.
- Tasks under an archived project or topic never appear (the engine leaves them out).
- The "Ask the assistant" button of Beacon's dashboard is added by `FEATURE-3496` PHASE06.

## PHASE01 — Reminder list & tiles

**Status:** DONE
**Branch:** `feature/feature-8fe6-phase01-reminder-list`

### Steps

1. Port `Services/ReminderFeed.cs` (debounced invalidation on any data change, the 15-minute timer,
   `Today`, `LoadAsync`, `CompleteTaskAsync`). `LoadAsync` returns the unfiltered reminders.
2. Port `ViewModels/Dashboard/ReminderGroupViewModel.cs` and `ReminderItemViewModel.cs`. In the item:
   remove the follow-up kinds from the icon mapping; add `string Location` (`Project › Topic`),
   `IReadOnlyList<string> Tags`, and `OpenTopicCommand`. Its constructor becomes
   `ReminderItemViewModel(Reminder reminder, Func<Reminder, Task> open, Func<Reminder, Task> complete, Action<Reminder> openTopic)`.
3. Replace the placeholder `ViewModels/Pages/DashboardPageViewModel.cs` by a port of Beacon's
   (`DashboardPageViewModel(ReminderFeed feed, ITaskEditorDialog taskEditor, IPageNavigator navigator, IUserFeedback feedback)`):
   - Tile counts `OverdueCount`, `DueTodayCount`, `DueSoonCount`, `BlockedCount`.
   - Open → `ITaskEditorDialog.ShowEditAsync(reminder.TaskId)`; Done →
     `ReminderFeed.CompleteTaskAsync(reminder.TaskId)`; location → `IPageNavigator.OpenTopic(reminder.TopicId)`.
   - Remove every member about follow-ups and the "Ask the assistant" command.
4. Replace `Views/Pages/DashboardPageView.axaml(.cs)` by a port of Beacon's: four tiles, the groups by
   severity, each row with its icon, title, detail, the location as a link-style button, and the Open
   and Done buttons. Remove the "Ask the assistant" button. Empty state: "Nothing needs your
   attention."
5. Register `ReminderFeed` (singleton) and update the registration of the page.

### Acceptance criteria

- `dotnet build`: 0 warnings (XAML warnings included), 0 errors. `dotnet test`: no failure.
- Launch check (PowerShell, repository root): start
  `src\Enigma.WorkTracker.Desktop\bin\Debug\net10.0\Enigma.WorkTracker.Desktop.exe` with
  `ENIGMA_WORKTRACKER_HOME` set to a new temporary folder, wait 8 seconds, the process is still
  running; stop it; the newest log file holds no Error or Fatal entry. Without a display, record the
  check as not run.
- A search for `FollowUp` and `Assistant` in `ViewModels/Dashboard/`, `DashboardPageViewModel.cs` and
  `DashboardPageView.axaml` finds nothing.
- By inspection: the page view model has four constructor parameters and four tile counts.

## PHASE02 — Filters & reminder settings

**Status:** TODO
**Branch:** `feature/feature-8fe6-phase02-filters-reminder-settings`

### Steps

1. In `DashboardPageViewModel`:
   - Keep the last unfiltered list from `ReminderFeed.LoadAsync`.
   - Add `ObservableCollection<EditorOption<Guid?>> ProjectOptions`, `TopicOptions` and
     `ObservableCollection<EditorOption<string?>> TagOptions`, each starting with an "All projects" /
     "All topics" / "All tags" entry whose value is `null`, followed by the distinct projects (by
     name), the topics of the selected project (by name) and the tags (alphabetical) found in the
     unfiltered list.
   - Add `SelectedProject`, `SelectedTopic`, `SelectedTag`, `bool HasFilter`, `ClearFiltersCommand`.
     Selecting a project resets the topic. `TopicOptions` holds only its "All topics" entry while no
     project is selected.
   - After each load, rebuild the options and keep a selection only if its value is still offered;
     otherwise it returns to the "All" entry.
   - Tiles and groups are computed from
     `new ReminderFilter { ProjectId, TopicId, Tag }.Apply(unfiltered)`.
2. In `Views/Pages/DashboardPageView.axaml`, add a filter bar above the tiles: three `ComboBox`
   controls (Project, Topic, Tag) and a "Clear filters" button visible when `HasFilter` is true. The
   Topic box is disabled while no project is selected. When the filter matches nothing: "Nothing
   matches the filter." with the "Clear filters" button.
3. Port `ViewModels/Settings/ReminderSettingsViewModel.cs` and
   `Views/Settings/ReminderSettingsView.axaml(.cs)` with two values, "Due soon (days)" and "Waiting
   becomes stale after (days)". Remove the recent-meeting value. Add `Reminders` to
   `SettingsSections` and show the section after Storage. Saving the settings refreshes the dashboard
   (through the settings store's `Changed` event, as in Beacon).
4. Register the new view model.

### Acceptance criteria

- `dotnet build`: 0 warnings (XAML warnings included), 0 errors. `dotnet test`: no failure.
- The launch check of PHASE01 passes.
- By inspection of `DashboardPageViewModel.cs`: filtering goes through `ReminderFilter.Apply` (no
  second filter implementation), and the constructor still has four parameters.
- A search for `RecentMeeting` in `src/` finds nothing.

## Out of scope

- Saving the filter between sessions; saved views.
- Reminders for follow-ups; operating-system notifications; a badge on the navigation rail beyond
  what Beacon's shell already shows.
- Charts and statistics.
- A Desktop test project (the filter logic is tested in Core, `FEATURE-4B5E` PHASE04).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which filters? | Project, Topic (within the project), Tag | They are the three ways the data is organized; the draft asks to "add the possibility to filter" | Status and priority filters: the severity groups and tiles already separate them |
| Where do the filter choices come from? | From the reminders currently shown | No extra service dependency, and no choice that gives an empty dashboard | Listing every project and topic: most would show nothing |
| Is the filter remembered? | For the session only | A forgotten saved filter hides overdue work the next morning | Persisting it in `settings.json` |
| Fourth tile | "Due soon" | Follow-up reviews no longer exist; due-soon is the next most useful count | Three tiles; an "Urgent" tile (overlaps Overdue and Due today) |
| Follow-ups on the dashboard? | None | A follow-up is a record of the past with no due date or open state | A "recent follow-ups" list: not asked, and the timeline shows it per topic |
| Jump from a reminder to its topic? | Yes, the location is a link | With topics spread over projects the user needs the context of a task | Showing the location as plain text |
