# FEATURE-82CB — Library editors for long texts

## Summary

The descriptions of a task and of a follow-up and the assistant's message box are now `MultiLineTextEditor`s: no plain
`TextBox` is left. The library's template could not be used as it is, so the application has its own. It also corrects
the description of a project and of a topic, which used this editor already.

## Files/modules touched

- Created: `src/Enigma.WorkTracker.Desktop/Styles/Editors.axaml`,
  `tests/Enigma.WorkTracker.Desktop.UnitTests/Views/LongTextEditorTests.cs`
- Modified: `src/Enigma.WorkTracker.Desktop/`: `App.axaml`, `Views/Assistant/AssistantPanelView.axaml`,
  `Views/Pages/FollowUpEditorPageView.axaml`, `Views/Pages/TaskEditorPageView.axaml`
- Modified: `docs/roadmap.md`, `docs/plan/FEATURE-82CB.md`

## Measured with the library's own template (1.6.0)

| What | Library | With the application's template |
|---|---|---|
| Frame of an empty field in a room 251 px high | 36 px | The whole room |
| Width of a line of 200 words in a field 300 px wide | 7430 px, not wrapped | 296 px, wrapped |
| `MinLines="6"`, as the project form asks | Ignored | 6 lines |
| Right-click menu | None | Cut, Copy, Paste |

## Deviations & follow-ups

- The plan foresaw a control theme based on the library's. A style that replaces the template alone is enough, and the
  library's colours and states go on applying.
- **For Enigma.Avalonia.Desktop**: the four rows of the table are worth correcting in the library. `Editors.axaml` can
  then be removed.

## Build/test evidence

- Baseline: see `FEATURE-DDAB-PHASE01.md`.
- `dotnet build Enigma.WorkTracker.slnx`: 0 warnings, 0 errors, no `AVLN` line. Two fix cycles, both for mistakes in the
  new tests.
- Whole suite: 1363 total, 1255 passed, 108 skipped, 0 failed. 7 tests added: no plain `TextBox` in the markup; the two
  descriptions fill their page, wrap and scroll; Tab in a follow-up; the message box grows, then scrolls at 160 px;
  Enter and Shift+Enter in it; the lines of a form's description; the menu of every editor.
- Off-screen renders, looked at: the two editor pages, the project form, and the message box empty and full.

## Documentation sweep

- Nothing stale.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The menu: only for the three fields converted? | For every editor | The three had it and would have lost it, and it is one setter for all | The three only |
| A long placeholder | Wraps, as in the former message box | In a narrow panel it would be cut off | One line |
