# CODE-REVIEW-81F1-PHASE01 — [Medium] Styles for the repeated groups

## Summary

The repeated groups of setters are styles in `Styles/AppStyles.axaml`: `error-line` (7 places),
`empty-state` (7), `drop-placeholder` (4), and one rule for the two link-like buttons. The question card is
a `card`, and the projects page states each opacity once.

## Files/modules touched

- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-81F1.md`;
  `src/Enigma.WorkTracker.Desktop/Styles/`: `AppStyles.axaml`;
  `src/Enigma.WorkTracker.Desktop/Views/Assistant/`: `AssistantPanelView.axaml`;
  `src/Enigma.WorkTracker.Desktop/Views/Exchange/`: `ExchangeDialogView.axaml`;
  `src/Enigma.WorkTracker.Desktop/Views/Pages/`: `DashboardPageView.axaml`, `FollowUpEditorPageView.axaml`,
  `ProjectsPageView.axaml`, `TaskEditorPageView.axaml`, `TopicPageView.axaml`;
  `src/Enigma.WorkTracker.Desktop/Views/Projects/`: `ProjectEditorView.axaml`, `TopicEditorView.axaml`

## Deviations & follow-ups

- The drop placeholder is a `ContentControl` whose template the style sets: a style cannot give a panel its
  children. The page keeps the two heights and the rule that shows it.
- A disabled link button now has no fill, as the row title already had; the dashboard's is never disabled.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1210 total, 1129 passed, 81 skipped, 0 failed.
- 52 off-screen renders (26 scenes, dark and light) of the tree before and after: identical pixel by pixel.
  One draw of one scene differed by a few pixels of an icon in the navigation rail; so did two draws of the
  unchanged tree.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
