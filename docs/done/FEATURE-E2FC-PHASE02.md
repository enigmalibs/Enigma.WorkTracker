# FEATURE-E2FC-PHASE02 — Tasks and timeline split view

## Summary

- **The topic page shows its tasks above its timeline** in one grid, in place of the two tabs.
  - Each section has a title ("Tasks", "Timeline") at the start of its toolbar.
  - The two sections are separated by a 1 px line with a `DotsSix` grip.
  - A transparent 13 px `GridSplitter` over the line resizes them; each keeps at least 120 px.
- **The default split** is computed once per opening of the page, after the first load
  (`TopicSplit.Default`). A section that needs less than half of the height gets what it needs (at
  least 120 px) and the other takes the rest; when both need more than half, each gets half.
- **A dragged split is kept for the topic.** `TopicPageViewModel.SplitRatio` keeps it, in memory,
  until another topic is opened.
- **Smaller description.** The topic description's `MaxHeight` is now 120.

## Files/modules touched

Modified:
- `src/Enigma.WorkTracker.Desktop/ViewModels/Pages/TopicPageViewModel.cs`
- `src/Enigma.WorkTracker.Desktop/Views/Pages/TopicPageView.axaml(.cs)`
- `docs/roadmap.md`, `docs/plan/FEATURE-E2FC.md`

## Deviations & follow-ups

- None: the steps were applied as written. `TopicSplit.FromRatio` got a one-line summary.
- **Not checked by eye:** the split and the splitter's drag. The launch check cannot drive the UI.
  Follow-up: open a topic with few tasks and many follow-ups, then drag the bar.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| None | — | The plan gave the markup and the code |

## Build/test evidence

Baseline: see `docs/done/FEATURE-E378.md` (clean, strict rule).

Green on the first run, with no fix cycle:
- `dotnet build`: Build succeeded, 0 warnings (XAML included), 0 errors.
- `dotnet test`: total 661, succeeded 588, failed 0, skipped 73.
- **Launch check:** the app was still running after 8 s. The newest log has 0 `[ERR]`/`[FTL]` lines.
- **Search:** `TabControl` and `TabItem` in `TopicPageView.axaml`: no match.
- **By inspection of `TopicSplit.Default`:**
  - `(100, 900, 800)` gives 120 px and star;
  - `(900, 100, 800)` gives star and 120 px;
  - `(300, 900, 800)` gives 300 px and star;
  - `(900, 900, 800)` gives two star rows.
- **By inspection of the view:**
  - `OnDetachedFromVisualTree` unsubscribes from the view model.
  - The row heights are written in `TryApplySplit` only.
- **§7 sweep:** no user doc describes the topic page's layout; nothing to edit.
