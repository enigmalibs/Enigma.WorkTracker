# FEATURE-86D5-PHASE02 — Side-by-side or stacked split

## Summary

The topic page lays its tasks and its timeline out side by side (tasks left, timeline right: the
default) or stacked (tasks above). Two buttons in the page header, left of Refresh, switch between
them; the choice is saved in `settings.json` as `topicSplit` and a file without it reads as side by
side. The bar between the lists drags horizontally or vertically to match. Side by side opens at half
and half; stacked keeps the content-based default. A dragged split is kept for the topic while the
layout stays, and starts again from the layout's default when it changes.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Core/Settings/TopicSplitOrientation.cs`
- Created: `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicLayoutViewModel.cs`
- Modified: `src/Enigma.WorkTracker.Core/Settings/AppSettings.cs`
- Modified: `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicPaneViewModel.cs`
- Modified: `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/TopicPageViewModel.cs`
- Modified: `src/Enigma.WorkTracker.Desktop/Composition/ServiceCollectionExtensions.cs`
- Modified: `src/Enigma.WorkTracker.Desktop/Views/Pages/TopicPageView.axaml`, `TopicPageView.axaml.cs`
- Modified: `tests/Enigma.WorkTracker.Core.UnitTests/Settings/JsonAppSettingsStoreTests.cs`
- Modified: `README.md`, `docs/roadmap.md`, `docs/plan/FEATURE-86D5.md`

## Deviations & follow-ups

- The two buttons are `RadioButton`s drawn with the `ToggleButton` theme (`Theme="{DynamicResource {x:Type ToggleButton}}"`)
  rather than `ToggleButton`s: a radio button cannot be unchecked by a second click, so one layout is
  always chosen without the view model fighting the control.
- Step 9 (search boxes `MinWidth`/`MaxWidth`) was not done: a text box in a wrap panel takes its
  minimum width when empty, which would have shrunk the boxes to 160 px everywhere. The columns' 280-px
  minimum already leaves room for the 260-px boxes; the toolbars wrap.
- Follow-up: with the assistant panel open on a narrow window, the page can be narrower than the two
  280-px columns; the right column is then clipped. Switching to stacked fixes it for the user; an
  automatic fallback was not asked for.
- `TopicSplit` gained `MinColumn` and `SideBySideRatio`; `TryApplySplit` works on columns or rows.

## Build/test evidence

Baseline: see `docs/done/FEATURE-86D5-PHASE01.md` (0 warnings; 707 tests, 631 passed, 76 skipped).

- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.WorkTracker.slnx`: 710 total, 634 passed, 76 skipped, 0 failed. New:
  `Defaults_PutTheTopicSectionsSideBySide`, `TopicSplit_RoundTrips_AsAString`,
  `Load_AFileWithoutTopicSplit_PutsTheSectionsSideBySide`.
- Launch check without `settings.json` and with `{ "topicSplit": "Stacked" }`: running after 8 s, no
  `Error` or `Fatal` entry.
- Headless run of the real main window (a scratch harness outside the repository: Avalonia.Headless
  with Skia, a temporary home, one project, a topic with 12 tasks and 10 follow-ups, the topic opened
  through `IPageNavigator.OpenTopic`):
  - opened side by side: 3 columns, sections 541 px each, a 16-px splitter with `ResizeDirection=Columns`
    and a 6-px bar; the task list's padding `0,0,16,0`;
  - a click on "Tasks above the timeline": 3 rows, the splitter `Rows` and 16 px high, the setting
    saved as `Stacked`; a second click leaves it checked; back to side by side restores the columns;
  - started with `"topicSplit": "Stacked"` in `settings.json`: opens stacked;
  - screenshots checked: the scrollbars run beside the cards, not over them.

## Documentation sweep

- `README.md`, after **Concepts**: a paragraph on the two layouts, the buttons and the bar.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Toggle or radio buttons? | Radio buttons in the toggle-button theme | One of two layouts is always chosen; the group handles the unchecking |
| Search box width in a half-width column? | Unchanged (260 px) | The column minimum leaves room; a min/max width would shrink every box |
| How to verify the layout without a display? | A scratch headless harness driving the real window | The launch check stops at the Dashboard and cannot open a topic |
