# FEATURE-86D5-PHASE01 — Scrollbar room and a wider split bar

## Summary

The page lists' vertical scrollbars no longer cover the items: a `ScrollViewer.page-list` style class
gives them a 16-px right padding, which the Fluent scrollbar is drawn over. The bar between the tasks
and the timeline is now a `GridSplitter.section-splitter`: a 16-px band that takes the pointer, a
visible 6-px rounded bar (`EnigmaBorderSubtleBrush`, `EnigmaBorderBrush` under the pointer or while
dragged, `EnigmaAccentBrush` when it has the keyboard focus) and the grip icon drawn in its template.
The style already covers a vertical bar (`ResizeDirection=Columns`, grip `DotsSixVertical`) for PHASE02.

## Files/modules touched

- Modified: `src/Enigma.WorkTracker.Desktop/Styles/AppStyles.axaml`
- Modified: `src/Enigma.WorkTracker.Desktop/Views/Pages/TopicPageView.axaml`
- Modified: `src/Enigma.WorkTracker.Desktop/Views/Pages/ProjectsPageView.axaml`
- Modified: `src/Enigma.WorkTracker.Desktop/Views/Pages/DashboardPageView.axaml`
- Modified: `src/Enigma.WorkTracker.Desktop/Views/Pages/SettingsPageView.axaml`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-86D5.md`

## Deviations & follow-ups

- The grip icon moved into the splitter's template instead of sitting beside it in the grid: it stays
  centred on the bar whatever the orientation, and the 1-px line `Border` went with it.
- The five scroll viewers keep their own margins; none had a padding before, so nothing is doubled.
- The launch check reaches the Dashboard only (the start page); the topic page's new bar is checked by
  the XAML compiler and by reading, not on screen: there is no display automation in this run.

## Build/test evidence

Run baseline (taken on `feature/2026-12-18-cards-packaging-release` after the planning commit
`770a39d`, before this dev):

- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors (XAML included).
- `dotnet test --solution Enigma.WorkTracker.slnx`: 707 total, 631 passed, 76 skipped (the tests that
  need a database server, Claude Code or a browser), 0 failed.
- Launch check (Debug executable, temporary `ENIGMA_WORKTRACKER_HOME`, 8 s): running, no `Error` or
  `Fatal` log entry.

This dev:

- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.WorkTracker.slnx`: 707 total, 631 passed, 76 skipped, 0 failed.
- Launch check: running after 8 s, no `Error` or `Fatal` entry.
- By inspection: the five scroll viewers carry `page-list`; the splitter is 16 px with a 6-px bar.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where does the grip go? | In the splitter's template | One element to place per orientation; the style picks the glyph |
| A focus look for the bar? | The accent colour on `:focus-visible` | A `GridSplitter` resizes with the arrow keys; the user must see it has the focus |
