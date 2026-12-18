# FEATURE-E2FC-PHASE04 — Timeline expander cards

## Summary

- **Each follow-up is a `SettingsCardExpander`.** The header holds the `Note` icon and the title. The
  description line is the card's `Summary`: the date while expanded; while collapsed, the date, "—"
  and the description's preview.
- **The 150 px date column is gone:** the date starts the summary line.
- **The preview ends with "…"** when the description is cut at 240 characters.
- **The content of an expanded card** is the rendered markdown, or "No description". The markdown is
  still handed to the view only while the card is expanded (`RenderedDescription`).
- **Edit and Delete** are two icon buttons beside the card, outside the expander, each with an
  automation name.
- **"Expand all" and "Collapse all"** in the timeline toolbar act on every card of the topic. They are
  disabled when the topic has no follow-up.
- **The card's own toggle is removed** (`ToggleCommand`, `ToggleText`): the expander's header toggles.
  Reloading the same topic keeps each card's expanded state, even for a card without a description.

## Files/modules touched

Modified:
- `src/Enigma.WorkTracker.Desktop/ViewModels/FollowUps/FollowUpCardViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicTimelineViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/ViewModels/Projects/TopicPaneViewModel.cs`,
  `ViewModels/Projects/TopicTasksViewModel.cs` (summaries only)
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TopicPageView.axaml`
- `docs/roadmap.md`, `docs/plan/FEATURE-E2FC.md`

## Deviations & follow-ups

- **Summaries updated beyond the plan.** Three XML summaries still said "tab" since PHASE02 removed
  the tabs: `TopicPaneViewModel.Tasks` / `Timeline` / `ShowAsync` and the class summaries of
  `TopicTasksViewModel` and `TopicTimelineViewModel`. They now say "section", "tasks" or "timeline".
  No code changed.
- **Expanding a card is mouse-only.** `SettingsCardExpander` has no keyboard toggle; it is out of
  scope here and belongs in `Enigma.Avalonia.Desktop`.
- **Not checked by eye.** The launch check cannot drive the UI. Follow-up: open a topic with long
  summaries and try Expand all / Collapse all.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where the two commands' can-execute is refreshed | After the cards are rebuilt in `LoadAsync`, the only place `Cards` changes | The plan's "at the end of `LoadAsync`"; the early returns leave `Cards` untouched |

## Build/test evidence

Baseline: see `docs/done/FEATURE-E378.md` (clean, strict rule).

Green on the first run, with no fix cycle:
- `dotnet build`: Build succeeded, 0 warnings (XAML included), 0 errors.
- `dotnet test`: total 661, succeeded 588, failed 0, skipped 73.
- **Launch check:** the app was still running after 8 s. The newest log has 0 `[ERR]`/`[FTL]` lines.
- **Search:** `ToggleCommand` / `ToggleText` in `ViewModels/FollowUps/` and in
  `TopicPageView.axaml`: no match.
- **By inspection:**
  - `RenderedDescription` is `IsExpanded ? _description : null`.
  - The Edit and Delete buttons are in column 1 of the card's grid, outside the expander, each with
    `AutomationProperties.Name`.
- **§7 sweep:** no user doc describes the timeline cards; nothing to edit.
