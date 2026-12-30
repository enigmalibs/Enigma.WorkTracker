# CODE-REVIEW-6432 — [Low] Literals and no-op attributes

## Summary

The drag shadow is one resource per theme (`WorkTrackerDragShadow`), the statuses of a task's menu take their
names from `DisplayText`, the card's chevron is a named geometry, and the three attributes that restated a
default are gone.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/Presentation/`: `LabelConverters.cs`;
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Views/`: `TaskMenuTests.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-6432.md`;
  `src/Enigma.WorkTracker.Desktop/Styles/`: `AppColors.axaml`, `WorkCard.axaml`;
  `src/Enigma.WorkTracker.Desktop/Views/Pages/`: `ProjectsPageView.axaml`, `TopicPageView.axaml`

## Deviations & follow-ups

- The plan put the statuses on the row's ViewModel as a list. The menu is flat (actions, statuses, delete), so
  a bound list would have needed a submenu, one more step for the user. One style names each status item from
  its value instead (`LabelConverters.TaskStatus`), and `TaskMenuTests` fails if a status is missing.
- On the dark theme the shadow is stronger (50 % black, was 31 %): it was almost invisible there. The light
  one is unchanged.
- The chevron stays the library's own path, now named: a Phosphor caret would differ from the settings cards
  shown next to it.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1284 total, 1176 passed, 108 skipped, 0 failed.
- `TaskMenuTests`: eight statuses, in the order of the enum, under their labels, the task's own disabled.
- Off-screen renders: 48 of 52 identical; the four others are the dark drag scenes, by the shadow only.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
