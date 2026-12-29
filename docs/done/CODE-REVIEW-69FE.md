# CODE-REVIEW-69FE — [Medium] Code-behind reads templates

## Summary

Reordering finds its parts by a mark: `ReorderPart.IsList`, `IsHandle` and `IsTile`, set in the templates.
The code-behind no longer counts children, tests class names or names template types, so the templates can
change shape. A click on a project's header runs `ToggleExpandedCommand`, as its caret does.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/Views/`: `ReorderPart.cs`
- Modified: `docs/`: `roadmap.md`; `docs/plan/`: `CODE-REVIEW-69FE.md`;
  `src/Enigma.WorkTracker.Desktop/Views/Pages/`: `ProjectsPageView.axaml`, `ProjectsPageView.axaml.cs`,
  `TopicPageView.axaml.cs`; `tests/Enigma.WorkTracker.Desktop.UnitTests/Views/`: `ProjectReorderTests.cs`

## Deviations & follow-ups

- The timeline's right-press rule on the topic page takes no mark: it needs the library's own expander, which
  it finds by type, and the card's `Content`, which is a public property. Its search is one call now.
- The classes `tile-header` and `topic-list`, which only the code-behind read, are gone.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-6203.md`.
- Build: 0 warnings, 0 errors, no `AVLN` line. Tests: 1210 total, 1129 passed, 81 skipped, 0 failed.
- `ProjectReorderTests`: a topic and a project really dragged in the headless window, the parts found by
  their marks, and a click on the header or on the caret that toggles once.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| None | — | The plan covered it | — |
