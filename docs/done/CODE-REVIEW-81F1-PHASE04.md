# CODE-REVIEW-81F1-PHASE04 — [Medium] Templates for repeated items

## Summary

The question option has one template for its two buttons, the dashboard's count tile one for its four uses,
and the two section toolbars of the topic page share a style that holds everything they had in common: what
is left on each line is its own text, icon and command. Every location of the finding is closed.

## Files/modules touched

- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-81F1.md`;
  `src/Enigma.WorkTracker.Desktop/Styles/`: `AppStyles.axaml`;
  `src/Enigma.WorkTracker.Desktop/Views/Assistant/`: `AssistantPanelView.axaml`;
  `src/Enigma.WorkTracker.Desktop/Views/Pages/`: `DashboardPageView.axaml`, `TopicPageView.axaml`

## Deviations & follow-ups

- The toolbars share a style and not a control: their parts wrap one by one, which a control with a slot
  for "the others" would have changed.
- The review's locations, one by one: styles in phase 1, button contents in phase 2, editor headers,
  dialogs and menus in phase 3, options, tiles and toolbars here. None is left as it was.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1212 total, 1131 passed, 81 skipped, 0 failed.
- 52 off-screen renders before and after: 46 identical; the edges of the dashboard's tiles (6 renders)
  differ by at most 2 of 255. The comparison caught two selectors that did not match at first: the search
  box and the padding of the tiles.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
